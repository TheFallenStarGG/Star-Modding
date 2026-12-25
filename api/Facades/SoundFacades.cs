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
            set
            {
                try
                {
                    var cue = Reach.Get<object>(this, "cue");
                    Reach.Set(cue, "Pitch", value);
                }
                catch (Exception e)
                {
                    Log.Once("Could not set a sound's pitch: " + e.Message);
                }
            }
        }
    }
}
