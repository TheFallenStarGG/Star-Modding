using System;

namespace StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6
{
    // PC members missing from the Android sound interfaces; "this" is really the game's object
    public class SoundBankFacade : IRewriteFacade
    {
        private SoundBankFacade() { }

        public void AddCue(object definition)
        {
            try
            {
                Reach.Call(Reach.Get<object>(this, "soundBank"), "AddCue", definition);
            }
            catch (Exception e)
            {
                Log.Once("Could not add a custom sound: " + e.Message);
            }
        }

        public bool Exists(string name)
        {
            try
            {
                // ask MonoGame directly, since the game's wrapper may substitute a default cue
                var bank = Reach.Get<object>(this, "soundBank");
                return Reach.Call<object>(bank, "GetCue", name) != null;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    public class CueFacade : IRewriteFacade
    {
        private CueFacade() { }

        public float Pitch
        {
            get => Read("Pitch", 0f);
            set => Write("Pitch", value);
        }

        public float Volume
        {
            get => Read("Volume", 1f);
            set => Write("Volume", value);
        }

        public bool IsPitchBeingControlledByRPC => false;

        private float Read(string name, float fallback)
        {
            try
            {
                return Reach.Get<float>(Reach.Get<object>(this, "cue"), name);
            }
            catch (Exception)
            {
                return fallback;
            }
        }

        private void Write(string name, float value)
        {
            try
            {
                Reach.Set(Reach.Get<object>(this, "cue"), name, value);
            }
            catch (Exception e)
            {
                Log.Once("Could not set a sound's " + name + ": " + e.Message);
            }
        }
    }
}
