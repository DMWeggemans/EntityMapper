`dotnet pack src/EntityMapper.Core/EntityMapper.Core.csproj -c Release -o ./.local`
`dotnet nuget locals global-packages --clear`
`dotnet restore --no-cache --force`
`dotnet build --no-incremental`