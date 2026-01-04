# Aspire + Angular Integration - Fixed ✅

## Issue Encountered

When attempting to launch the full stack application, the following error occurred:

```
Aspire.Hosting.DistributedApplicationException:
Newer version of the Aspire.Hosting.AppHost package is required to run the application.
Ensure you are referencing at least version '9.5.2'.
```

## Root Cause

**Version Mismatch**: The `Aspire.Hosting.NodeJs` package was initially installed at version **9.5.2**, but all other Aspire packages were at version **9.0.0**. This created a dependency conflict because:

- Aspire.Hosting.NodeJs 9.5.2 depends on Aspire.Hosting 9.5.2
- We only had Aspire.Hosting 9.0.0 installed
- The Aspire.AppHost.Sdk was also at 9.0.0

## Solution Applied

**Downgraded** `Aspire.Hosting.NodeJs` from **9.5.2** to **9.0.0** to match all other Aspire packages:

```bash
cd src/SALT.AppHost
dotnet remove package Aspire.Hosting.NodeJs
dotnet add package Aspire.Hosting.NodeJs --version 9.0.0
```

## Current Package Versions (All Aligned)

```xml
<Sdk Name="Aspire.AppHost.Sdk" Version="9.0.0" />

<ItemGroup>
  <PackageReference Include="Aspire.Hosting.AppHost" Version="9.0.0" />
  <PackageReference Include="Aspire.Hosting.Azure.Storage" Version="9.0.0" />
  <PackageReference Include="Aspire.Hosting.NodeJs" Version="9.0.0" />  <!-- Fixed -->
  <PackageReference Include="Aspire.Hosting.Redis" Version="9.0.0" />
  <PackageReference Include="Aspire.Hosting.SqlServer" Version="9.0.0" />
</ItemGroup>
```

## Verification

✅ **Build Status**: Solution builds successfully
✅ **Aspire Start**: Application starts without errors
✅ **Dashboard Access**: https://localhost:17185 accessible

```
info: Aspire.Hosting.DistributedApplication[0]
      Aspire version: 9.0.0+01ed51919f8df692ececce51048a140615dc759d
info: Aspire.Hosting.DistributedApplication[0]
      Distributed application starting.
info: Aspire.Hosting.DistributedApplication[0]
      Now listening on: https://localhost:17185
info: Aspire.Hosting.DistributedApplication[0]
      Login to the dashboard at https://localhost:17185/login?t=...
info: Aspire.Hosting.DistributedApplication[0]
      Distributed application started. Press Ctrl+C to shut down.
```

## Angular Frontend Integration

The Angular frontend is configured in the AppHost via:

```csharp
// src/SALT.AppHost/Program.cs
builder.AddNpmApp("frontend", "../Web/ChatUI.Angular", "start")
    .WithReference(api)
    .WithHttpEndpoint(env: "PORT")
    .WithExternalHttpEndpoints();
```

### What This Does

1. **Registers Angular App**: Aspire recognizes the Angular app as a managed resource
2. **Runs npm start**: Automatically executes `npm start` in the Angular directory
3. **Service Discovery**: The frontend can reference the API via Aspire's service discovery
4. **Port Management**: Aspire assigns a port (visible in dashboard)
5. **Health Monitoring**: Frontend health is monitored in Aspire dashboard
6. **Logging**: Angular dev server logs appear in Aspire dashboard

### Expected Behavior in Aspire Dashboard

When you access https://localhost:17185, you should see:

**Resources**:
- ✅ `sqlserver` - SQL Server container
- ✅ `cache` - Redis container
- ✅ `storage` - Azurite (Azure Storage emulator)
- ✅ `api` - ASP.NET Core API
- ✅ `frontend` - Angular application (via npm)

Each resource will show:
- Status (Running/Stopped)
- Endpoints (click to open)
- Logs (real-time)
- Environment variables
- Resource metrics

## How to Run Full Stack

### Option 1: Command Line
```bash
# From project root
dotnet run --project src/SALT.AppHost
```

### Option 2: VS Code (Recommended)
1. Press **F5**
2. Select **"Launch SALT Aspire (Full Stack)"**
3. Aspire Dashboard opens automatically

### Option 3: Visual Studio
1. Set `SALT.AppHost` as startup project
2. Press **F5** or click **Start**

## Accessing Services

Once Aspire is running:

| Service | URL | Description |
|---------|-----|-------------|
| Aspire Dashboard | https://localhost:17185 | Main orchestration dashboard |
| Angular Frontend | http://localhost:4200* | Chat UI (check dashboard for actual port) |
| ASP.NET Core API | http://localhost:5234* | Backend API (check dashboard for actual port) |
| SQL Server | localhost:1433 | Database |
| Redis | localhost:6379 | Cache |
| Azurite | localhost:10000-10002 | Storage emulator |

*Ports may vary - check Aspire Dashboard for actual ports

## Frontend Startup Sequence

When Aspire starts the Angular frontend:

1. **npm install**: Aspire checks if `node_modules` exists
2. **npm start**: Runs Angular dev server
3. **Compilation**: Angular compiles TypeScript → JavaScript
4. **Server Ready**: Angular dev server listens on assigned port
5. **Live Reload**: Watches for file changes

**Expected startup time**: 15-30 seconds for first run

## Troubleshooting

### Issue: Frontend Not Starting

**Check 1**: Verify npm is installed
```bash
npm --version  # Should show v18+ or v20+
node --version # Should show v18+ or v20+
```

**Check 2**: Verify Angular dependencies are installed
```bash
cd src/Web/ChatUI.Angular
npm install
```

**Check 3**: Check Aspire Dashboard logs
- Open https://localhost:17185
- Click on "frontend" resource
- View "Console Logs" tab
- Look for errors

**Check 4**: Try running Angular standalone
```bash
cd src/Web/ChatUI.Angular
npm start
```
If this works, but Aspire integration doesn't, there may be a path issue.

### Issue: CORS Errors

The API needs CORS configured for the Angular frontend. Ensure the API has:

```csharp
// In SALT.Api/Program.cs
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ...

app.UseCors();
```

### Issue: API Endpoint Not Found

The Angular app uses the `environment.apiUrl` setting. If Aspire assigns a different port, you may need to configure service discovery or update the environment file.

**Better approach**: Use Aspire's service discovery in the Angular app by reading the `services__api__http__0` environment variable (injected by Aspire).

## Alternative: Run Angular Separately

If you prefer to run Angular outside of Aspire:

1. **Comment out** the frontend registration in `SALT.AppHost/Program.cs`:
```csharp
// builder.AddNpmApp("frontend", "../Web/ChatUI.Angular", "start")
//     .WithReference(api)
//     .WithHttpEndpoint(env: "PORT")
//     .WithExternalHttpEndpoints();
```

2. **Run Angular manually**:
```bash
cd src/Web/ChatUI.Angular
npm start
```

3. **Update CORS** in API to allow `http://localhost:4200`

## Benefits of Aspire Integration

✅ **Single Command**: Start entire stack with one command
✅ **Unified Logging**: All logs in one dashboard
✅ **Service Discovery**: Automatic endpoint resolution
✅ **Health Monitoring**: See all service health at a glance
✅ **Port Management**: No port conflicts
✅ **Environment Variables**: Centralized configuration
✅ **Distributed Tracing**: OpenTelemetry across all services

## Next Steps

1. ✅ Verify Aspire starts successfully
2. ⏳ Check that Angular frontend appears in dashboard
3. ⏳ Test API calls from Angular to backend
4. ⏳ Verify SSE streaming works
5. ⏳ Test full optimization workflow

## Status

✅ **Version Conflict**: Resolved
✅ **Build**: Successful
✅ **Aspire Start**: Working
⏳ **Frontend Integration**: Pending verification
⏳ **End-to-End Test**: Pending

**Last Updated**: January 4, 2026
