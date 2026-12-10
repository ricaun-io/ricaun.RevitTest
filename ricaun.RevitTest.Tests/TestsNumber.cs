using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RevitTest.Sample
{
    public class TestsNumber
    {
        public static IEnumerable<int> GetNumbers()
        {
            return Enumerable.Range(1, 1000);
        }

        [TestCaseSource(nameof(GetNumbers))]
        public void TestNumberSmall(int number)
        {
            Console.WriteLine(number);
            Assert.True(true);
        }
    }
}