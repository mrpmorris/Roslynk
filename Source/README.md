# Source

## Overview

`Source` holds the Roslynk solution (`Morris.Roslynk.slnx`) and its shared build configuration: `Directory.Build.props` (latest C#, nullable, implicit usings, warnings as errors), `Directory.Packages.props` (central package versions) and `.editorconfig` (tabs of width 4, Allman braces, file-scoped namespaces, usings outside namespaces, CRLF for C#/VB); projects declare their own target frameworks (the product and test projects target .NET 11), with the fixture solutions under `TestFixtures/`.

## Subdirectories & Boundaries

- App: [App](App/README.md) - the solution's projects: engine, host, dev host, tests.
- TestFixtures — fixture solutions restored on demand by the test projects; excluded from these contracts (scope: [R-4](../docs/specs/README.md)).