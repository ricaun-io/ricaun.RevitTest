using ricaun.RevitTest.Command;

namespace ricaun.RevitTest.Console
{
    internal class Program
    {
        static void Main(string[] args)
        {
#if DEBUG
            if (args.Length == 0)
            {
                args = new string[]
                {
#if NET
                    "-f", @"D:\Users\ricau\source\repos\RevitTest\RevitTest.Samples\bin\Debug\net8.0-windows\RevitTest.Samples.dll",
#else
                    "-f", @"D:\Users\ricau\source\repos\RevitTest\RevitTest.Samples\bin\Debug\net48\RevitTest.Samples.dll",
#endif
                    "-o", "console",
                    "-l"
                };
            }
#endif
            var result = RunTest.ParseArguments<Revit.RevitRunTestService>(args);
        }
    }
}