# Configuration

The API reads its settings from environment variables in production. A double underscore (`__`) separates the
levels, so `Jwt:Key` is written `Jwt__Key`.

| Variable | Required | Example / default | Meaning |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | yes | `Production` | Turns off Swagger and HTTPS redirection inside the container |
| `ConnectionStrings__DefaultConnection` | yes | `Server=db;Database=FieldServiceDb;User Id=sa;Password=...;TrustServerCertificate=True` | SQL Server connection |
| `Jwt__Key` | yes | 64 random bytes, base64 | Signs the login tokens. Secret. Changing it signs everybody out |
| `Jwt__Issuer` / `Jwt__Audience` | no | `FieldServiceApi` / `FieldServiceClient` | Token issuer and audience |
| `Jwt__AccessTokenMinutes` | no | `15` | Access token lifetime |
| `Jwt__RefreshTokenDays` | no | `14` | Refresh token lifetime |
| `Admin__Email` / `Admin__Password` / `Admin__FullName` | first start | | Creates the platform admin account if it doesn't exist. An existing account is never changed |
| `Database__MigrateOnStartup` | deployed | `true` | Applies database migrations when the API starts |
| `ForwardedHeaders__TrustAllProxies` | in Docker | `true` | Trusts the reverse proxy's forwarded address. Only when the API is reachable only through the proxy |
| `Cors__AllowedOrigins__0` | development only | `http://localhost:4200` | Browser origins allowed to call the API. Empty in production (same origin) |