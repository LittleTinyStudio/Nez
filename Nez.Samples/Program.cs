using System;
using System.Linq;
using System.IO;

namespace Nez.Samples
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Directory.SetCurrentDirectory(AppContext.BaseDirectory);
            using var game = new Game1(args.Contains("--smoke-test"), args.Contains("--ninja-auto-battle"));
            game.Run();
        }
    }
}
