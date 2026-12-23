#define _GNU_SOURCE
#include <dlfcn.h>
#include <errno.h>
#include <jni.h>
#include <link.h>
#include <stdint.h>
#include <stdio.h>
#include <string.h>
#include <sys/mman.h>
#include <unistd.h>

__attribute__((visibility("default"))) int *__errno_location(void) {
    return &errno;
}

__attribute__((visibility("default"))) long sysconf(int name) {
    if (name == 30) return getpagesize();
    long (*real)(int) = (long (*)(int)) dlsym(RTLD_NEXT, "sysconf");
    return real ? real(name) : -1;
}

typedef struct {
    ElfW(Addr) base;
    const ElfW(Sym) *symbols;
    const char *strings;
    const uint32_t *gnu;
} Library;

static int find_library(struct dl_phdr_info *info, size_t size, void *data) {
    Library *library = data;
    if (!info->dlpi_name || !strstr(info->dlpi_name, "libmonosgen-2.0.so")) return 0;
    for (int i = 0; i < info->dlpi_phnum; i++) {
        if (info->dlpi_phdr[i].p_type != PT_DYNAMIC) continue;
        const ElfW(Dyn) *entry = (const ElfW(Dyn) *) (info->dlpi_addr + info->dlpi_phdr[i].p_vaddr);
        library->base = info->dlpi_addr;
        for (; entry->d_tag != DT_NULL; entry++) {
            ElfW(Addr) address = entry->d_un.d_ptr;
            if (address < info->dlpi_addr) address += info->dlpi_addr;
            if (entry->d_tag == DT_SYMTAB) library->symbols = (const ElfW(Sym) *) address;
            if (entry->d_tag == DT_STRTAB) library->strings = (const char *) address;
            if (entry->d_tag == DT_GNU_HASH) library->gnu = (const uint32_t *) address;
        }
        return 1;
    }
    return 0;
}

static void *find_symbol(const Library *library, const char *name) {
    uint32_t hash = 5381;
    for (const unsigned char *c = (const unsigned char *) name; *c; c++) hash = hash * 33 + *c;
    uint32_t bucket_count = library->gnu[0];
    uint32_t first = library->gnu[1];
    uint32_t bloom_size = library->gnu[2];
    const ElfW(Addr) *bloom = (const ElfW(Addr) *) (library->gnu + 4);
    const uint32_t *buckets = (const uint32_t *) (bloom + bloom_size);
    const uint32_t *chain = buckets + bucket_count;
    uint32_t index = buckets[hash % bucket_count];
    if (index < first) return NULL;
    for (;; index++) {
        uint32_t value = chain[index - first];
        const ElfW(Sym) *symbol = library->symbols + index;
        if ((value | 1) == (hash | 1) && strcmp(library->strings + symbol->st_name, name) == 0) {
            return symbol->st_shndx == SHN_UNDEF ? NULL : (void *) (library->base + symbol->st_value);
        }
        if (value & 1) return NULL;
    }
}

static int always_allow(void *function) {
    static const uint32_t code[2] = {0x52800020, 0xd65f03c0};
    if (memcmp(function, code, sizeof(code)) == 0) return 1;
    uintptr_t page = (uintptr_t) getpagesize();
    uintptr_t start = (uintptr_t) function & ~(page - 1);
    size_t size = (((uintptr_t) function + sizeof(code) + page - 1) & ~(page - 1)) - start;
    char *copy = mmap(NULL, size, PROT_READ | PROT_WRITE, MAP_PRIVATE | MAP_ANONYMOUS, -1, 0);
    if (copy == MAP_FAILED) return 0;
    memcpy(copy, (void *) start, size);
    memcpy(copy + ((uintptr_t) function - start), code, sizeof(code));
    if (mprotect(copy, size, PROT_READ | PROT_EXEC) != 0
            || mremap(copy, size, size, MREMAP_MAYMOVE | MREMAP_FIXED, (void *) start) == MAP_FAILED) {
        munmap(copy, size);
        return 0;
    }
    __builtin___clear_cache((char *) start, (char *) (start + size));
    return 1;
}

#define LOAD(result, name, ...) \
    result (*name)(__VA_ARGS__) = (result (*)(__VA_ARGS__)) find_symbol(&library, #name); \
    if (!name) return (*env)->NewStringUTF(env, "Missing in the game runtime: " #name)

static jstring run(JNIEnv *env, const char *path) {
    Library library = {0};
    dl_iterate_phdr(find_library, &library);
    if (!library.symbols || !library.strings || !library.gnu) {
        return (*env)->NewStringUTF(env, "Game runtime not found");
    }
    LOAD(void *, mono_get_root_domain, void);
    LOAD(void *, mono_thread_attach, void *);
    LOAD(void *, mono_domain_assembly_open, void *, const char *);
    LOAD(void *, mono_assembly_get_image, void *);
    LOAD(void *, mono_class_from_name, void *, const char *, const char *);
    LOAD(void *, mono_class_get_method_from_name, void *, const char *, int);
    LOAD(void *, mono_runtime_invoke, void *, void *, void **, void **);
    LOAD(char *, mono_string_to_utf8, void *);
    LOAD(void, mono_free, void *);
    LOAD(int, mono_method_can_access_method, void *, void *);
    LOAD(int, mono_method_can_access_field, void *, void *);
    if (!always_allow((void *) mono_method_can_access_method)
            || !always_allow((void *) mono_method_can_access_field)) {
        return (*env)->NewStringUTF(env, "Could not turn off the game runtime's access checks");
    }

    void *domain = mono_get_root_domain();
    if (!domain) return (*env)->NewStringUTF(env, "Game runtime has not started");
    mono_thread_attach(domain);
    void *assembly = mono_domain_assembly_open(domain, path);
    if (!assembly) return (*env)->NewStringUTF(env, "The game runtime could not open StarHost.dll");
    void *type = mono_class_from_name(mono_assembly_get_image(assembly), "StarModding", "Host");
    if (!type) return (*env)->NewStringUTF(env, "StarModding.Host could not be loaded");
    void *method = mono_class_get_method_from_name(type, "Start", 0);
    if (!method) return (*env)->NewStringUTF(env, "StarModding.Host.Start could not be loaded");
    void *error = NULL;
    void *value = mono_runtime_invoke(method, NULL, NULL, &error);
    if (error || !value) return (*env)->NewStringUTF(env, "StarModding.Host.Start failed");
    char *text = mono_string_to_utf8(value);
    jstring result = (*env)->NewStringUTF(env, text);
    mono_free(text);
    return result;
}

JNIEXPORT jstring JNICALL Java_com_starmodding_app_ModHost_run(JNIEnv *env, jclass type, jstring path) {
    const char *chars = (*env)->GetStringUTFChars(env, path, NULL);
    jstring result = run(env, chars);
    (*env)->ReleaseStringUTFChars(env, path, chars);
    return result;
}
