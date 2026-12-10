using NUnit.Framework;
using System;
using System.Threading.Tasks;

namespace ricaun.RevitTest.Shared.Tests
{
    internal class PipeTests
    {
        PipeTestServer pipeTestServer = new PipeTestServer();
        PipeTestClient pipeTestClient = new PipeTestClient();

        [OneTimeSetUp]
        public void Initialize()
        {
            pipeTestServer.Initialize();
            pipeTestClient.Initialize();
        }

        [OneTimeTearDown]
        public void Cleanup()
        {
            pipeTestServer.Dispose();
            pipeTestClient.Dispose();
        }

        [Test]
        public async Task TestPipeCommunication()
        {
            var text = string.Empty;
            pipeTestServer.ClientMessage.PropertyChanged += (sender, e) =>
            {
                var response = sender as TestRequest;
                if (e.PropertyName == nameof(TestRequest.Info))
                {
                    var info = response.Info;
                    text += $"{info}\n";
                }
            };
            for (int i = 0; i < 10; i++)
            {
                pipeTestClient.Update(response => response.Info = $"Client is sending a request {i}");
            }
            await Task.Delay(1000); // Wait for the server to process the message
            Console.WriteLine(text);
            var split = text.Trim().Split('\n');
            Assert.AreEqual(10, split.Length);
        }
    }
}
