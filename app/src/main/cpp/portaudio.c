#include <aaudio/AAudio.h>
#include <pthread.h>
#include <stdatomic.h>
#include <stdint.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>

#define PA_OK 0
#define PA_INVALID_CHANNELS (-9998)
#define PA_INVALID_DEVICE (-9996)
#define PA_FORMAT_NOT_SUPPORTED (-9994)
#define PA_NO_MEMORY (-9992)
#define PA_NULL_CALLBACK (-9989)
#define PA_BAD_STREAM (-9988)
#define PA_UNAVAILABLE (-9985)
#define PA_FLOAT32 1u
#define PA_INT16 8u
#define INPUT_DEVICE 0
#define OUTPUT_DEVICE 1

typedef struct {
    int structVersion;
    const char *name;
    int hostApi;
    int maxInputChannels;
    int maxOutputChannels;
    double defaultLowInputLatency;
    double defaultLowOutputLatency;
    double defaultHighInputLatency;
    double defaultHighOutputLatency;
    double defaultSampleRate;
} PaDeviceInfo;

typedef struct {
    int device;
    int channelCount;
    unsigned long sampleFormat;
    double suggestedLatency;
    void *hostApiSpecificStreamInfo;
} PaStreamParameters;

typedef struct {
    double inputBufferAdcTime;
    double currentTime;
    double outputBufferDacTime;
} PaStreamCallbackTimeInfo;

typedef int (*PaStreamCallback)(const void *, void *, unsigned long,
                                const PaStreamCallbackTimeInfo *, unsigned long, void *);
typedef void (*PaStreamFinishedCallback)(void *);

typedef struct {
    int versionMajor;
    int versionMinor;
    int versionSubMinor;
    const char *versionControlRevision;
    const char *versionText;
} PaVersionInfo;

typedef struct {
    AAudioStream *stream;
    int channels;
    aaudio_format_t format;
    size_t frameBytes;
} Side;

typedef struct {
    Side input;
    Side output;
    int rate;
    int32_t frames;
    PaStreamCallback callback;
    PaStreamFinishedCallback finished;
    void *userData;
    pthread_t thread;
    int started;
    atomic_int running;
    atomic_int active;
} Stream;

static const PaDeviceInfo devices[] = {
    {2, "Microphone", 0, 1, 0, 0.02, 0.0, 0.1, 0.0, 48000.0},
    {2, "Speaker", 0, 0, 2, 0.0, 0.02, 0.0, 0.1, 48000.0},
};

static const PaVersionInfo version = {19, 7, 0, "star", "PortAudio for Android (AAudio)"};

static double now(void) {
    struct timespec time;
    clock_gettime(CLOCK_MONOTONIC, &time);
    return time.tv_sec + time.tv_nsec / 1e9;
}

static int open_side(Side *side, aaudio_direction_t direction, int rate, int32_t frames) {
    AAudioStreamBuilder *builder;
    if (AAudio_createStreamBuilder(&builder) != AAUDIO_OK) return PA_UNAVAILABLE;
    AAudioStreamBuilder_setDirection(builder, direction);
    AAudioStreamBuilder_setSampleRate(builder, rate);
    AAudioStreamBuilder_setChannelCount(builder, side->channels);
    AAudioStreamBuilder_setFormat(builder, side->format);
    AAudioStreamBuilder_setPerformanceMode(builder, AAUDIO_PERFORMANCE_MODE_LOW_LATENCY);
    if (direction == AAUDIO_DIRECTION_INPUT) {
        AAudioStreamBuilder_setInputPreset(builder, AAUDIO_INPUT_PRESET_VOICE_COMMUNICATION);
    }
    aaudio_result_t result = AAudioStreamBuilder_openStream(builder, &side->stream);
    AAudioStreamBuilder_delete(builder);
    if (result != AAUDIO_OK) {
        side->stream = NULL;
        return PA_UNAVAILABLE;
    }
    if (direction == AAUDIO_DIRECTION_OUTPUT) {
        int32_t burst = AAudioStream_getFramesPerBurst(side->stream);
        int32_t size = frames > burst ? frames : burst;
        AAudioStream_setBufferSizeInFrames(side->stream, size * 2);
    }
    return PA_OK;
}

static void close_side(Side *side) {
    if (side->stream == NULL) return;
    AAudioStream_close(side->stream);
    side->stream = NULL;
}

static int reopen(Stream *stream, Side *side, aaudio_direction_t direction) {
    close_side(side);
    if (open_side(side, direction, stream->rate, stream->frames) != PA_OK) return 0;
    return AAudioStream_requestStart(side->stream) == AAUDIO_OK;
}

static int transfer(Stream *stream, Side *side, aaudio_direction_t direction, char *buffer) {
    int32_t done = 0;
    while (done < stream->frames && atomic_load(&stream->running)) {
        char *position = buffer + done * side->frameBytes;
        aaudio_result_t result = direction == AAUDIO_DIRECTION_INPUT
                ? AAudioStream_read(side->stream, position, stream->frames - done, 100000000LL)
                : AAudioStream_write(side->stream, position, stream->frames - done, 100000000LL);
        if (result == AAUDIO_ERROR_DISCONNECTED) {
            if (!reopen(stream, side, direction)) return 0;
        } else if (result < 0) {
            return 0;
        } else {
            done += result;
        }
    }
    return done == stream->frames;
}

static void *run(void *argument) {
    Stream *stream = argument;
    int hasInput = stream->input.stream != NULL;
    int hasOutput = stream->output.stream != NULL;
    char *input = hasInput ? calloc(stream->frames, stream->input.frameBytes) : NULL;
    char *output = hasOutput ? calloc(stream->frames, stream->output.frameBytes) : NULL;
    while (atomic_load(&stream->running) && (!hasInput || input) && (!hasOutput || output)) {
        if (input && !transfer(stream, &stream->input, AAUDIO_DIRECTION_INPUT, input)) break;
        if (output) memset(output, 0, stream->frames * stream->output.frameBytes);
        double time = now();
        PaStreamCallbackTimeInfo info = {time, time, time};
        int result = stream->callback(input, output, stream->frames, &info, 0, stream->userData);
        if (result == 2) break;
        if (output && !transfer(stream, &stream->output, AAUDIO_DIRECTION_OUTPUT, output)) break;
        if (result != 0) break;
    }
    free(input);
    free(output);
    atomic_store(&stream->active, 0);
    if (stream->finished) stream->finished(stream->userData);
    return NULL;
}

static int prepare(Side *side, const PaStreamParameters *parameters, int device, int maximum) {
    if (parameters->device != device) return PA_INVALID_DEVICE;
    if (parameters->channelCount < 1 || parameters->channelCount > maximum) return PA_INVALID_CHANNELS;
    unsigned int format = (unsigned int) parameters->sampleFormat;
    size_t sample;
    if (format == PA_INT16) {
        side->format = AAUDIO_FORMAT_PCM_I16;
        sample = 2;
    } else if (format == PA_FLOAT32) {
        side->format = AAUDIO_FORMAT_PCM_FLOAT;
        sample = 4;
    } else {
        return PA_FORMAT_NOT_SUPPORTED;
    }
    side->channels = parameters->channelCount;
    side->frameBytes = sample * side->channels;
    return PA_OK;
}

int Pa_GetVersion(void) {
    return 0x130700;
}

const PaVersionInfo *Pa_GetVersionInfo(void) {
    return &version;
}

const char *Pa_GetErrorText(int error) {
    switch (error) {
        case PA_OK: return "Success";
        case PA_INVALID_CHANNELS: return "Invalid number of channels";
        case PA_INVALID_DEVICE: return "Invalid device";
        case PA_FORMAT_NOT_SUPPORTED: return "Sample format not supported";
        case PA_NO_MEMORY: return "Insufficient memory";
        case PA_NULL_CALLBACK: return "No callback";
        case PA_BAD_STREAM: return "Invalid stream";
        case PA_UNAVAILABLE: return "Device unavailable (check the microphone permission)";
        default: return "Audio error";
    }
}

int Pa_Initialize(void) {
    return PA_OK;
}

int Pa_Terminate(void) {
    return PA_OK;
}

int Pa_GetDeviceCount(void) {
    return 2;
}

int Pa_GetDefaultInputDevice(void) {
    return INPUT_DEVICE;
}

int Pa_GetDefaultOutputDevice(void) {
    return OUTPUT_DEVICE;
}

const PaDeviceInfo *Pa_GetDeviceInfo(int device) {
    return device == INPUT_DEVICE || device == OUTPUT_DEVICE ? &devices[device] : NULL;
}

void Pa_Sleep(long milliseconds) {
    struct timespec time = {milliseconds / 1000, (milliseconds % 1000) * 1000000L};
    nanosleep(&time, NULL);
}

int Pa_OpenStream(Stream **result, const PaStreamParameters *input, const PaStreamParameters *output,
                  double rate, unsigned long frames, unsigned long flags,
                  PaStreamCallback callback, void *userData) {
    (void) flags;
    if (callback == NULL) return PA_NULL_CALLBACK;
    if (input == NULL && output == NULL) return PA_INVALID_DEVICE;
    Stream *stream = calloc(1, sizeof(Stream));
    if (stream == NULL) return PA_NO_MEMORY;
    stream->rate = (int) rate;
    stream->frames = frames ? (int32_t) frames : 480;
    stream->callback = callback;
    stream->userData = userData;
    int error = PA_OK;
    if (input) error = prepare(&stream->input, input, INPUT_DEVICE, 1);
    if (error == PA_OK && output) error = prepare(&stream->output, output, OUTPUT_DEVICE, 2);
    if (error == PA_OK && input) {
        error = open_side(&stream->input, AAUDIO_DIRECTION_INPUT, stream->rate, stream->frames);
    }
    if (error == PA_OK && output) {
        error = open_side(&stream->output, AAUDIO_DIRECTION_OUTPUT, stream->rate, stream->frames);
    }
    if (error != PA_OK) {
        close_side(&stream->input);
        close_side(&stream->output);
        free(stream);
        return error;
    }
    *result = stream;
    return PA_OK;
}

int Pa_StopStream(Stream *stream) {
    if (stream == NULL) return PA_BAD_STREAM;
    atomic_store(&stream->running, 0);
    if (stream->started) {
        pthread_join(stream->thread, NULL);
        stream->started = 0;
    }
    if (stream->input.stream) AAudioStream_requestStop(stream->input.stream);
    if (stream->output.stream) AAudioStream_requestStop(stream->output.stream);
    return PA_OK;
}

int Pa_AbortStream(Stream *stream) {
    return Pa_StopStream(stream);
}

int Pa_StartStream(Stream *stream) {
    if (stream == NULL) return PA_BAD_STREAM;
    if (stream->started) Pa_StopStream(stream);
    if (stream->input.stream && AAudioStream_requestStart(stream->input.stream) != AAUDIO_OK) return PA_UNAVAILABLE;
    if (stream->output.stream && AAudioStream_requestStart(stream->output.stream) != AAUDIO_OK) return PA_UNAVAILABLE;
    atomic_store(&stream->running, 1);
    atomic_store(&stream->active, 1);
    if (pthread_create(&stream->thread, NULL, run, stream) != 0) {
        atomic_store(&stream->active, 0);
        return PA_NO_MEMORY;
    }
    stream->started = 1;
    return PA_OK;
}

int Pa_CloseStream(Stream *stream) {
    if (stream == NULL) return PA_BAD_STREAM;
    Pa_StopStream(stream);
    close_side(&stream->input);
    close_side(&stream->output);
    free(stream);
    return PA_OK;
}

int Pa_SetStreamFinishedCallback(Stream *stream, PaStreamFinishedCallback callback) {
    if (stream == NULL) return PA_BAD_STREAM;
    stream->finished = callback;
    return PA_OK;
}

int Pa_IsStreamStopped(Stream *stream) {
    if (stream == NULL) return PA_BAD_STREAM;
    return !stream->started;
}

int Pa_IsStreamActive(Stream *stream) {
    if (stream == NULL) return PA_BAD_STREAM;
    return atomic_load(&stream->active);
}

double Pa_GetStreamTime(Stream *stream) {
    (void) stream;
    return now();
}

double Pa_GetStreamCpuLoad(Stream *stream) {
    (void) stream;
    return 0.0;
}
