# PICXYBLOX Scripts

## 🔨 build.ps1 — Local build helper (for developers; CI does the official builds)

```powershell
# Build the full solution
dotnet restore PICXYBLOX.sln
dotnet build PICXYBLOX.sln -c Release

# Run all tests
dotnet test tests/PICXYBLOX.UnitTests -c Release --no-build
dotnet test tests/PICXYBLOX.IntegrationTests -c Release --no-build
dotnet test tests/PICXYBLOX.UITests -c Release --no-build

# Publish portable build
dotnet publish src/PICXYBLOX.App -c Release -r win-x64 --self-contained true -o publish/portable
Compress-Archive -Path publish/portable/* -DestinationPath publish/PICXYBLOX-portable-win-x64.zip
```

## 🚀 release.ps1 — Tag a release (the heavy runner does the rest)

```powershell
git tag v1.0.0
git push origin v1.0.0
# → GitHub Actions "Release (Heavy Runner)" builds, tests and publishes the release.
```
