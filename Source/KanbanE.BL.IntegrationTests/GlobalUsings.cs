global using NUnit.Framework;

[assembly: Parallelizable(ParallelScope.Fixtures)]
[assembly: LevelOfParallelism(2)]
[assembly: System.Runtime.Versioning.SupportedOSPlatform("linux")]
