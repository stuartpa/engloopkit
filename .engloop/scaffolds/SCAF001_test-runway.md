# SCAF001 Test Runway

- Captured: 2026-12-22T22:43:09.0418151Z
- SDK: 10.0.405
- Framework: xUnit 2.9.2 / Microsoft.NET.Test.Sdk 17.11.1
- Terse command: ``dotnet test tests/EngLoopKit.Tests/EngLoopKit.Tests.csproj -c Debug --nologo --logger console;verbosity=detailed --filter FullyQualifiedName~EngLoopKit.Tests.RunwayBoundaryTests``
- Boundary test: ``EngLoopKit.Tests.RunwayBoundaryTests.RunwayBoundaryTest``
- Generated destination: ``tests/EngLoopKit.Loop.Generated/``
- Evidence digest: ``5e64e023f98566f75f8e23ffcc3e4865645011f4ee3a5d582676c2b36d51e069``

## Observations
- baseline-pass: exit=0, boundary=True, controlledFailure=False
- controlled-failure: exit=1, boundary=True, controlledFailure=True
- restored-pass: exit=0, boundary=True, controlledFailure=False
