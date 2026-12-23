using ricaun.NUnit;
using ricaun.Revit.Installation;
using ricaun.RevitTest.Command;
using ricaun.RevitTest.Command.Extensions;
using ricaun.RevitTest.Command.Utils;
using ricaun.RevitTest.Console.Revit.Services;
using ricaun.RevitTest.Shared;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace ricaun.RevitTest.Console.Revit.Utils
{

    /// <summary>
    /// RevitTestUtils
    /// </summary>
    public static class RevitTestUtils
    {
        private const int SleepMillisecondsBeforeFinish = 1000;
        private const int SleepMillisecondsDebuggerAttached = 1000;

        private const int TimeoutMinutesDefault = 10;
        private const int MinimalRevitVersion = 2019; // Application is not compatible with Revit 2018 or lower

        /// <summary>
        /// Get Test Full Names using RevitInstallation
        /// </summary>
        /// <param name="filePath"></param>
        /// <returns></returns>
        public static string[] GetTestFullNames(string filePath)
        {
            var tests = TestEngine.GetTestFullNames(filePath);
            if (RevitUtils.TryGetRevitVersion(filePath, out var revitVersion))
            {
                Log.WriteLine($"RevitTestUtils: {revitVersion}");
                LoggerTest($"RevitTestUtils: {revitVersion}");

                if (RevitInstallationUtils.InstalledRevit.TryGetRevitInstallationGreater(revitVersion, out RevitInstallation revitInstallation))
                {
                    LoggerTest($"GetTest Version {revitVersion}");
                    Log.WriteLine($"RevitTestUtils: {revitInstallation.InstallLocation}");
                    tests = TestEngine.GetTestFullNames(filePath, revitInstallation.InstallLocation);
                }

                foreach (var exception in TestEngine.Exceptions)
                {
                    Log.WriteLine($"RevitTestUtils.Exceptions: {exception}");
                }
                if (tests.Length == 0)
                {
                    throw new Exception($"Unable to read tests class using the Revit version {revitVersion}.");
                }
            }

#if DEBUG
            LoggerTest($"Test °C");
            LoggerTest($"Length {tests.Length}");
            LoggerTest($"TestEngine {TestEngine.Version.ToString(3)}");
            LoggerTest($"{AppUtils.GetInfo()}");
            if (LoggerTests.Any())
            {
                LoggerTests.AddRange(tests);
                return LoggerTests.ToArray();
            }
#endif

            return tests;
        }

        #region Debug
        private static List<string> LoggerTests = new List<string>();
        [Conditional("DEBUG")]
        private static void LoggerTest(object logger)
        {
            var loggerTest = $"{typeof(RevitTestUtils).FullName}(\"{logger}\")";
            Debug.WriteLine(loggerTest);
            LoggerTests.Add(loggerTest);
        }
        #endregion

        static int ConvertToRevitVersion(string revitVersion)
        {
            if (string.IsNullOrWhiteSpace(revitVersion))
            {
                return 0;
            }
            if (int.TryParse(revitVersion, out int revitVersionNumber))
            {
                return revitVersionNumber;
            }
            return 0;
        }

        /// <summary>
        /// Create Revit Server
        /// </summary>
        /// <param name="fileToTest"></param>
        /// <param name="revitVersion"></param>
        /// <param name="actionOutput"></param>
        /// <param name="forceLanguageToRevit"></param>
        /// <param name="forceToOpenNewRevit"></param>
        /// <param name="forceToCloseRevit"></param>
        /// <param name="timeoutMinutes"></param>
        /// <param name="testFilters"></param>
        public static void CreateRevitServer(
            string fileToTest,
            string revitVersion,
            Action<string> actionOutput = null,
            string forceLanguageToRevit = null,
            bool forceToOpenNewRevit = false,
            bool forceToCloseRevit = false,
            double timeoutMinutes = 0,
            params string[] testFilters)
        {
            int timeoutNotBusyCountMax = EnvironmentVariable.TimeoutNotBusyMaxSeconds;

            if (timeoutMinutes <= 0)
                timeoutMinutes = TimeoutMinutesDefault;

            var revitVersionNumber = ConvertToRevitVersion(revitVersion);

            if (revitVersionNumber == 0)
            {
                RevitUtils.TryGetRevitVersion(fileToTest, out revitVersionNumber);
            }

            if (!RevitInstallationUtils.InstalledRevit.TryGetRevitInstallationGreater(revitVersionNumber, out RevitInstallation revitInstallationExist))
            {
                var exceptionRevitNotExist = new Exception($"Installed Revit with version {revitVersionNumber} or greater not found.");

                var failTests = TestEngine.Fail(fileToTest, exceptionRevitNotExist, testFilters);
                actionOutput.Invoke(failTests.ToJson());

                Thread.Sleep(SleepMillisecondsBeforeFinish);
                return;
            }

            if (revitInstallationExist.Version < MinimalRevitVersion)
            {
                var exceptionRevitVersion = new Exception($"Revit version {revitInstallationExist.Version} is not compatible with the application, minimal Revit version {MinimalRevitVersion}.");

                var failTests = TestEngine.Fail(fileToTest, exceptionRevitVersion, testFilters);
                actionOutput.Invoke(failTests.ToJson());

                Thread.Sleep(SleepMillisecondsBeforeFinish);
                return;
            }

            try
            {
                TestEngine.GetTestFullNames(fileToTest, revitInstallationExist.InstallLocation);
                foreach (var ex in TestEngine.Exceptions)
                {
                    if (ex is NotSupportedException)
                        throw ex;
                }
            }
            catch (Exception ex)
            {
                var failTests = TestEngine.Fail(fileToTest, ex, testFilters);
                actionOutput.Invoke(failTests.ToJson());

                Thread.Sleep(SleepMillisecondsBeforeFinish);
                return;
            }

            int timeoutNotBusyCount = 0;
            bool sendFileWhenCreatedOrUpdated = true;
            bool testsFinishedForceToEnd = false;
            bool timeoutForceToEnd = false;

            Action<string, bool> resetSendFile = (file, exists) =>
            {
                sendFileWhenCreatedOrUpdated = exists;
            };

            var startWithJournal = GetHiddenMetadata(fileToTest);
            if (startWithJournal)
            {
                Log.WriteLine($"RevitTest: StartWithJournal is true, force to open new Revit section.");
                forceToOpenNewRevit = true;
            }

            using (new FileWatcher().Initialize(fileToTest, resetSendFile))
            {
                using (var appPlugin = CreateApplicationPlugin(startWithJournal))
                {
                    Debug.WriteLine($"Application Install: {appPlugin.Initialized}");

                    if (appPlugin.Initialized == false)
                    {
                        var exceptionAppPlugin = new Exception("Application not initialized.");
                        var failTests = TestEngine.Fail(fileToTest, exceptionAppPlugin, testFilters);
                        actionOutput.Invoke(failTests.ToJson());
                        Thread.Sleep(SleepMillisecondsBeforeFinish);
                        return;
                    }

                    UpdateRevitAddinFileUsingTestMetadata(appPlugin, fileToTest);

                    if (RevitInstallationUtils.InstalledRevit.TryGetRevitInstallationGreater(revitVersionNumber, out RevitInstallation revitInstallation))
                    {
                        Log.WriteLine(revitInstallation);

                        if (revitInstallation.TryGetProcess(out Process process) == false || forceToOpenNewRevit)
                        {
                            var startRevitLanguageArgument = RevitLanguageUtils.GetArgument(forceLanguageToRevit);
                            startRevitLanguageArgument = string.Join(" ", startRevitLanguageArgument, EnvironmentVariable.ProcessArguments);

                            void ForceMonitorHostPID(ProcessStartInfo processStartInfo)
                            {
                                if (forceToCloseRevit)
                                {
                                    var processId = Process.GetCurrentProcess().Id.ToString();
                                    processStartInfo.UseShellExecute = false;
                                    processStartInfo.EnvironmentVariables["RICAUN_REVITTEST_HOST_PID"] = processId;
                                    Log.WriteLine($"{revitInstallation}: Set EnvironmentVariable[RICAUN_REVITTEST_HOST_PID] {processId}");
                                }
                            }

                            if (startWithJournal & appPlugin.TryGetApplicationPluginsRevitAddin(
                                revitInstallation.Version,
                                out string addinFile))
                            {
                                var addinFolder = Path.GetDirectoryName(addinFile);

                                var startRevitLanguageArgumentSplit = startRevitLanguageArgument
                                    .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                                    .ToList();

                                startRevitLanguageArgumentSplit.Remove("/runmaximized"); // Remove Maximized to support hidden execution
                                startRevitLanguageArgumentSplit.Add("/runhidden"); // Force To run Hidden
                                startRevitLanguageArgumentSplit.Add("/nosplash"); // Force to not show splash screen

                                startRevitLanguageArgument = string.Join(" ", startRevitLanguageArgumentSplit);
                                forceToCloseRevit = true;

                                Log.WriteLine($"{revitInstallation}: StartWithJournal[{addinFolder}] {startRevitLanguageArgument}");
                                process = revitInstallation.StartWithJournal(ForceMonitorHostPID, addinFolder, startRevitLanguageArgument);
                            }
                            else
                            {
                                Log.WriteLine($"{revitInstallation}: Start {startRevitLanguageArgument}");
                                process = revitInstallation.Start(ForceMonitorHostPID, startRevitLanguageArgument);
                            }
                        }

                        var client = new PipeTestClient(process);
                        client.Initialize();

                        client.ServerMessage.PropertyChanged += (s, e) =>
                        {
                            var message = s as TestResponse;
                            LogDebug.WriteLine($"{revitInstallation}: PropertyChanged[ {e.PropertyName} ]");
                            LogDebug.WriteLine($"{revitInstallation}: {message}");
                            switch (e.PropertyName)
                            {
                                case nameof(TestResponse.Test):
                                    var test = message.Test;
                                    if (test is not null)
                                    {
                                        Log.WriteLine($"{revitInstallation}: {test.Time} \t {test}");
                                        actionOutput?.Invoke(test.ToJson());
                                        testsFinishedForceToEnd = false;
                                    }
                                    break;
                                case nameof(TestResponse.Info):
                                    var text = message.Info;
                                    if (text is not null)
                                    {
                                        Log.WriteLine($"{revitInstallation}: {text}");
                                    }
                                    break;
                                case nameof(TestResponse.IsTestFinish):
                                    var isTestFinish = message.IsTestFinish;
                                    if (isTestFinish)
                                    {
                                        Log.WriteLine($"{revitInstallation}: IsTestFinish = {isTestFinish}");
                                    }
                                    testsFinishedForceToEnd = true;
                                    break;
                            }
                        };

                        int timeoutSeconds = (int)timeoutMinutes * 60;
                        for (int i = 0; i <= timeoutSeconds; i++)
                        {
                            Thread.Sleep(1000);

                            if (i % 30 == 0 && i > 0)
                            {
                                Log.WriteLine($"{revitInstallation}: Execution time is {i / 60.0} minutes, maximum {timeoutMinutes} minutes.");
                            }

                            if (process.HasExited) break;

                            if (client.ServerMessage is null)
                                continue;

                            if (client.ServerMessage.IsBusy)
                                timeoutNotBusyCount = 0;
                            else
                                timeoutNotBusyCount++;

                            if (timeoutNotBusyCountMax > 0 && timeoutNotBusyCount > timeoutNotBusyCountMax)
                            {
                                var timeoutMessage = $"RevitTest: Timeout not busy for too long {timeoutNotBusyCountMax} seconds.";
                                Log.WriteLine($"{revitInstallation}: {timeoutMessage}");
                                var exceptionTimeoutTests = new Exception(timeoutMessage);
                                var timeoutTests = TestEngine.Fail(fileToTest, exceptionTimeoutTests, testFilters);
                                foreach (var testModel in timeoutTests.Tests.SelectMany(e => e.Tests))
                                {
                                    actionOutput.Invoke(testModel.ToJson());
                                }
                                Thread.Sleep(SleepMillisecondsBeforeFinish);
                                break;
                            }

                            if (i == timeoutSeconds)
                                timeoutForceToEnd = true;

                            if (timeoutForceToEnd)
                            {
                                var timeoutMessage = $"RevitTest: Timeout {timeoutMinutes} minutes.";
                                Log.WriteLine($"{revitInstallation}: {timeoutMessage}");
                                var exceptionTimeoutTests = new Exception(timeoutMessage);
                                var timeoutTests = TestEngine.Fail(fileToTest, exceptionTimeoutTests, testFilters);
                                foreach (var testModel in timeoutTests.Tests.SelectMany(e => e.Tests))
                                {
                                    actionOutput?.Invoke(testModel.ToJson());
                                }
                                Thread.Sleep(SleepMillisecondsBeforeFinish);
                                break;
                            }

                            if (client.ServerMessage.IsBusy)
                                continue;

                            if (testsFinishedForceToEnd)
                            {
                                Log.WriteLine($"{revitInstallation}: Tests Finished");
                                break;
                            }

                            if (sendFileWhenCreatedOrUpdated)
                            {
                                i = 0;
                                Log.WriteLine($"{revitInstallation}: TestFile: {Path.GetFileName(fileToTest)} TestFilters:{testFilters.ToJson()}");
                                process.AttachDTE();
                                if (DebuggerUtils.IsDebuggerAttached) Thread.Sleep(SleepMillisecondsDebuggerAttached);

                                client.Update((request) =>
                                {
                                    request.TestFilters = testFilters;
                                    request.TestPathFile = fileToTest;
                                    request.Info = AppUtils.GetInfo();
                                });
                                sendFileWhenCreatedOrUpdated = false;
                            }
                        }

                        client.Dispose();

                        //if (forceToCloseRevit)
                        //    processStarted = true;

                        process.DetachDTE();
                        if (DebuggerUtils.IsDebuggerAttached) Thread.Sleep(SleepMillisecondsDebuggerAttached);

                        if (forceToCloseRevit)
                        {
                            if (!process.HasExited)
                            {
                                Thread.Sleep(SleepMillisecondsBeforeFinish);
                                process.Kill();
                            }

                            Log.WriteLine($"{revitInstallation}: Exited");
                        }

                        Log.WriteLine($"{revitInstallation}: Finish");
                    }

                }
            }
        }

        private static void UpdateRevitAddinFileUsingTestMetadata(ApplicationPluginsDisposable appPlugin, string fileToTest)
        {
            var assemblyMetadatas = TestEngine.GetAssemblyMetadataAttributes(fileToTest);
            var vendorIdMetadata = assemblyMetadatas.FirstOrDefault(e => e.Key == MetadataVariable.VendorId);
            var addInIdMetadata = assemblyMetadatas.FirstOrDefault(e => e.Key == MetadataVariable.AddInId);
            appPlugin.UpdateRevitAddinFile(vendorIdMetadata?.Value, addInIdMetadata?.Value);
        }

        private static bool GetHiddenMetadata(string fileToTest)
        {
            var assemblyMetadatas = TestEngine.GetAssemblyMetadataAttributes(fileToTest);
            var hiddenMetadata = assemblyMetadatas.FirstOrDefault(e => e.Key == MetadataVariable.Hidden);
            return hiddenMetadata != null && bool.TryParse(hiddenMetadata.Value, out var result) && result;
        }

        #region private
        private static ApplicationPluginsDisposable CreateApplicationPlugin(bool startWithJournal = false)
        {
            var application = new ApplicationPluginsDisposable(
                                Properties.Resources.ricaun_RevitTest_Application_bundle,
                                "ricaun.RevitTest.Application.bundle.zip");

            application.SetTempApplicationPluginsFolder(startWithJournal);
            application.SetException(ApplicationException);
            application.SetLog(ApplicationLog);

            return application.Initialize();
        }

        private static void ApplicationException(Exception exception)
        {
            LogDebug.WriteLine($"Application Error: {exception.Message}");
        }

        private static void ApplicationLog(string log)
        {
            LogDebug.WriteLine($"Application: {log}");
        }
        #endregion
    }

    public static class LogDebug
    {
        /// <summary>
        /// WriteLine
        /// </summary>
        /// <param name="value"></param>
        public static void WriteLine(string value)
        {
            Debug.WriteLine(value);
            if (DebuggerUtils.IsDebuggerAttached)
            {
                Log.WriteLine($"Debug: {value}");
            }
        }
    }
}