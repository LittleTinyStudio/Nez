using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;


namespace Nez
{
	public class SpriteEffect : Effect
	{
		EffectParameter _matrixTransformParam;


		public SpriteEffect() : this(new Microsoft.Xna.Framework.Graphics.SpriteEffect(Core.GraphicsDevice))
		{}

		// Clone the backend's stock shader instead of depending on private embedded resource names.
		SpriteEffect(Microsoft.Xna.Framework.Graphics.SpriteEffect source) : base(source)
		{
			source.Dispose();
			_matrixTransformParam = Parameters["MatrixTransform"];
		}


		public void SetMatrixTransform(ref Matrix matrixTransform)
		{
			_matrixTransformParam.SetValue(matrixTransform);
		}
	}
}
