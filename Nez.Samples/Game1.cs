using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Nez.Tweens;

namespace Nez.Samples
{
    public class Game1 : Core
    {
        readonly bool _smokeTest;
        readonly bool _ninjaAutoBattle;
        Type[] _sampleTypes;
        int _sampleIndex;
        int _frames;

        public Game1(bool smokeTest = false, bool ninjaAutoBattle = false)
        {
            _smokeTest = smokeTest;
            _ninjaAutoBattle = ninjaAutoBattle;
            Window.Title = "Nez Samples";
            if (smokeTest)
            {
                PauseOnFocusLost = false;
                IsFixedTimeStep = false;
            }
        }

        protected override void Initialize()
        {
            base.Initialize();
            Window.AllowUserResizing = true;
            if (!_smokeTest)
            {
                Scene = _ninjaAutoBattle ? new NinjaAutoBattleScene() : new BasicScene();
                return;
            }

            _sampleTypes = typeof(SampleScene).Assembly.GetTypes()
                .Where(type => !type.IsAbstract && typeof(SampleScene).IsAssignableFrom(type))
                .OrderBy(type => type.Name).ToArray();
            LoadSample();
        }

        protected override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (!_smokeTest || ++_frames < 12)
                return;

            System.Console.WriteLine($"PASS {_sampleTypes[_sampleIndex].Name}");
            _frames = 0;
            _sampleIndex++;
            if (_sampleIndex == _sampleTypes.Length)
            {
                System.Console.WriteLine($"PASS all {_sampleTypes.Length} sample scenes");
                Exit();
                return;
            }

            TweenManager.StopAllTweens();
            LoadSample();
        }

        void LoadSample()
        {
            System.Console.WriteLine($"Loading {_sampleTypes[_sampleIndex].Name}");
            Scene = (Scene)Activator.CreateInstance(_sampleTypes[_sampleIndex]);
        }
    }
}
