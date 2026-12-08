using NUnit.Framework;
using System;
using System.IO;

namespace ricaun.RevitTest.Tests
{
    public class TestsFile
    {
        const string FILE_NAME = "file.txt";

        [Test]
        public void Test1Write()
        {
            File.WriteAllText(FILE_NAME, DateTime.Now.ToString());
        }

        [Test]
        public void Test2Read()
        {
            Assert.IsTrue(File.Exists(FILE_NAME));
            var text = File.ReadAllText(FILE_NAME);
            Console.WriteLine(text);
        }

        [Test]
        public void Test3Delete()
        {
            if (File.Exists(FILE_NAME))
                File.Delete(FILE_NAME);
        }

    }

    public class TestsFolder
    {
        const string FILE_FOLDER = "folder";
        const string FILE_NAME = "file.txt";
        static string FILE = Path.Combine(FILE_FOLDER, FILE_NAME);

        [Test]
        public void Test3FolderDelete()
        {
            if (Directory.Exists(FILE_FOLDER))
                Directory.Delete(FILE_FOLDER, true);
        }

        [Test]
        public void Test2FolderFiles()
        {
            if (Directory.Exists(FILE_FOLDER))
            {
                var files = Directory.GetFiles(FILE_FOLDER);
                foreach (var file in files)
                {
                    Console.WriteLine(file);
                }
            }
        }

        [Test]
        public void Test0FolderCreate()
        {
            Directory.CreateDirectory(FILE_FOLDER);
        }

        [Test]
        public void Test1FileWrite()
        {
            File.WriteAllText(FILE, DateTime.Now.ToString());
        }

        [Test]
        public void Test2FileRead()
        {
            Assert.IsTrue(File.Exists(FILE));
            var text = File.ReadAllText(FILE);
            Console.WriteLine(text);
        }

        [Test]
        public void Test3FileDelete()
        {
            File.Delete(FILE);
        }

    }

    public class TestsFilePathTooLong
    {
        const string FILE_NAME = "file-path-too-long.txt";
        private string GetBigPathFileName() => Path.Combine(Guid.NewGuid().ToString(), Guid.NewGuid().ToString(), Guid.NewGuid().ToString(), FILE_NAME);
        [Test]
        public void TestFileInfo()
        {
            // Check the issue: https://github.com/ricaun-io/ricaun.RevitTest/issues/48
            // To prevent the `PathTooLongException` in .NET Framework, you can use the following switches in your application configuration file (Revit.exe.config):
            if (AppContext.TryGetSwitch("Switch.System.IO.BlockLongPaths", out bool blockLongPaths))
                Console.WriteLine($"Switch.System.IO.BlockLongPaths: {blockLongPaths}");
            if (AppContext.TryGetSwitch("Switch.System.IO.UseLegacyPathHandling", out bool legacy))
                Console.WriteLine($"Switch.System.IO.UseLegacyPathHandling: {legacy}");

            // if path too long the `PathTooLongException` happens. Only in .NET Framework, not in .NET Core.
            var path = GetBigPathFileName();
            var fileInfo = new FileInfo(path);
            var lenght = fileInfo.FullName.Length;
            Console.WriteLine($"FullLenght: {lenght} TestLenght:{path.Length}");
        }
    }
}