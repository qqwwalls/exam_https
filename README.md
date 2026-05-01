# Bookstore

## Run locally

This app uses SQL Server at `localhost:1433`. Start the database first:

```bash
docker compose up -d
```

Then run the web app:

```bash
dotnet run --project Bookstore.App/Bookstore.App.csproj
```

The app applies Entity Framework migrations on startup and then listens at:

```text
http://localhost:5000
```

If `docker` is not installed, install Docker Desktop for macOS first, or change
`Bookstore.App/appsettings.json` to point at another reachable SQL Server.
