using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_5
{
    public class SpriteBatchFacade : SpriteBatch, IRewriteFacade
    {
        private SpriteBatchFacade() : base(null) { }

        public new void Begin()
        {
            Reach.Call(this, "Begin");
        }

        public new void Begin(SpriteSortMode sortMode, BlendState blendState)
        {
            Reach.Call(this, "Begin", sortMode, blendState);
        }

        public new void Begin(SpriteSortMode sortMode, BlendState blendState, SamplerState samplerState, DepthStencilState depthStencilState, RasterizerState rasterizerState)
        {
            Reach.Call(this, "Begin", sortMode, blendState, samplerState, depthStencilState, rasterizerState);
        }

        public new void Begin(SpriteSortMode sortMode, BlendState blendState, SamplerState samplerState, DepthStencilState depthStencilState, RasterizerState rasterizerState, Effect effect)
        {
            Reach.Call(this, "Begin", sortMode, blendState, samplerState, depthStencilState, rasterizerState, effect);
        }

        public new void Begin(SpriteSortMode sortMode, BlendState blendState, SamplerState samplerState, DepthStencilState depthStencilState, RasterizerState rasterizerState, Effect effect, Matrix transformMatrix)
        {
            Reach.Call(this, "Begin", sortMode, blendState, samplerState, depthStencilState, rasterizerState, effect, transformMatrix);
        }
    }
}
