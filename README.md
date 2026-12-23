`dotnet pack package.slnf -c Release -o ./artifacts/nupkg`
`dotnet nuget locals global-packages --clear`
`dotnet restore --no-cache --force`
`dotnet build --no-incremental`