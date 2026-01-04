# SALT - Multistate Tax Optimization AI System

A quantum-enhanced multistate tax optimization system built with .NET 8, Aspire, and Q# for automating U.S. state and local tax (SALT) compliance across all 50 states.

## 🚀 Features

- **Multi-State Tax Compliance**: Automated tax calculations for all 50 U.S. states
- **Quantum Optimization**: Q# integration for exploring optimal tax strategies (planned)
- **Real-Time Explainability**: Server-Sent Events (SSE) streaming for live optimization insights (planned)
- **Enterprise-Grade Security**: SOC 2, IRS Pub 1075, GDPR/CCPA compliant architecture
- **Aspire Orchestration**: Single-command local development with .NET Aspire

## 📋 Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [Visual Studio 2022](https://visualstudio.microsoft.com/) or [VS Code](https://code.visualstudio.com/)
- [.NET Aspire workload](https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/setup-tooling)

## 🏗️ Architecture

### 5-Layer Architecture

1. **Angular Chat UI** - Interactive chat interface (planned)
2. **ASP.NET Core API** - RESTful API with Swagger/OpenAPI
3. **Tax Computation Engine** - Deterministic tax calculations (in development)
4. **Quantum Optimization Core** - Q# quantum search algorithms (planned)
5. **Data & Rules Storage** - Azure SQL with versioned jurisdiction rules

### Technology Stack

- **Backend**: ASP.NET Core 8.0, C# 12
- **Frontend**: Angular 17+ (planned)
- **Quantum**: Q# with Azure Quantum (planned)
- **Database**: SQL Server (local) / Azure SQL (production)
- **Cache**: Redis
- **Storage**: Azurite (local) / Azure Blob Storage (production)
- **Orchestration**: .NET Aspire
- **Telemetry**: OpenTelemetry + Application Insights

## 🚀 Getting Started

### 1. Clone the Repository

```bash
git clone https://github.com/your-org/QAI.git
cd QAI
```

### 2. Install .NET Aspire Workload

```bash
dotnet workload install aspire
```

### 3. Start the System

```bash
dotnet run --project src/SALT.AppHost
```

This single command starts:
- **SQL Server** container (port 1433)
- **Azurite** storage emulator (ports 10000-10002)
- **Redis** cache (port 6379)
- **SALT API** (port 5000/5001)

### 4. Access the Services

- **API**: https://localhost:5001
- **Swagger UI**: https://localhost:5001/swagger
- **Aspire Dashboard**: http://localhost:15888

## 📊 Aspire Dashboard

The Aspire Dashboard provides unified observability:

- **Resources Tab**: All running containers and projects
- **Console Logs**: Real-time logs from all services
- **Traces**: Distributed tracing across API → Database → Cache
- **Metrics**: Performance metrics (CPU, memory, requests)

Access at: **http://localhost:15888**

## 🔌 API Endpoints

### Tax Cases

```http
GET    /api/taxcase              # List all tax cases
GET    /api/taxcase/{id}         # Get specific tax case
POST   /api/taxcase              # Create new tax case
PUT    /api/taxcase/{id}         # Update tax case
DELETE /api/taxcase/{id}         # Delete tax case
```

### Scenarios

```http
GET    /api/taxcase/{id}/scenarios              # List scenarios
GET    /api/taxcase/{id}/scenarios/{scenarioId} # Get specific scenario
```

### Example: Create Tax Case

```bash
curl -X POST https://localhost:5001/api/taxcase \
  -H "Content-Type: application/json" \
  -d '{
    "name": "2024 Multi-State Filing",
    "entityGroup": {
      "name": "ABC Corporation",
      "type": "CCorporation",
      "federalTaxableIncome": 5000000.00,
      "members": []
    },
    "taxYear": {
      "year": 2024,
      "start": "2024-01-01",
      "end": "2024-12-31",
      "isShortYear": false
    },
    "ruleSetVersionId": "00000000-0000-0000-0000-000000000000",
    "stateFactors": [
      {
        "state": "CA",
        "revenue": 2000000.00,
        "property": 500000.00,
        "payroll": 300000.00,
        "hasNexus": true,
        "nexusType": "Both"
      }
    ]
  }'
```

## 🗂️ Project Structure

```
QAI/
├── src/
│   ├── SALT.AppHost/                    # Aspire orchestration
│   ├── SALT.ServiceDefaults/             # Shared Aspire config
│   ├── Api/SALT.Api/                     # ASP.NET Core API
│   ├── Core/
│   │   └── SALT.Domain/                  # Domain entities
│   ├── Infrastructure/
│   │   └── SALT.Persistence/             # EF Core DbContext
│   └── Tax/                              # Tax engine (planned)
├── tests/                                # Unit, integration, E2E tests
└── deployment/azure/                     # Azure Bicep templates
```

## 🏛️ Domain Model

### Core Entities

- **TaxCase**: Multi-state tax filing case
- **EntityGroup**: Legal entity structure (corporation, partnership, etc.)
- **StateFactor**: Per-state revenue, property, payroll factors
- **TaxYear**: Calendar or fiscal year period
- **Scenario**: Tax optimization scenario with decision variables
- **StateResult**: Detailed state-by-state tax calculations
- **RuleSetVersion**: Versioned 50-state tax rules

### State Codes

Supports all 50 U.S. states + DC:
```csharp
public enum StateCode {
    AL, AK, AZ, AR, CA, CO, CT, DE, FL, GA,
    HI, ID, IL, IN, IA, KS, KY, LA, ME, MD,
    MA, MI, MN, MS, MO, MT, NE, NV, NH, NJ,
    NM, NY, NC, ND, OH, OK, OR, PA, RI, SC,
    SD, TN, TX, UT, VT, VA, WA, WV, WI, WY, DC
}
```

## 🧪 Testing

### Run All Tests

```bash
dotnet test
```

### Integration Tests with Aspire

Integration tests automatically spin up the full Aspire stack:

```csharp
public class TaxCaseIntegrationTests : IAsyncLifetime
{
    private DistributedApplication? _app;
    private HttpClient? _httpClient;

    public async Task InitializeAsync()
    {
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.SALT_AppHost>();
        _app = await appHost.BuildAsync();
        await _app.StartAsync();
        _httpClient = _app.CreateHttpClient("api");
    }
}
```

## 🔧 Development

### Add Database Migration

```bash
dotnet ef migrations add InitialCreate \
  --project src/Infrastructure/SALT.Persistence \
  --startup-project src/Api/SALT.Api
```

### Apply Migrations

Migrations are automatically applied on startup via:

```csharp
await app.Services.InitializeDatabaseAsync();
```

### Debug with Aspire

#### VS Code Launch Configurations

The project includes pre-configured launch settings in `.vscode/launch.json`:

**Quick Start:**
1. Press `F5` or select "Launch SALT Aspire (Full Stack)" from the debug dropdown
2. This automatically:
   - Builds the solution
   - Starts all services (SQL Server, Redis, Azurite, API)
   - Opens the Aspire Dashboard at http://localhost:15888
3. Set breakpoints in controllers/services
4. View distributed traces in real-time

**Available Configurations:**
- **Launch SALT Aspire (Full Stack)** - Recommended for development
  - Starts entire Aspire orchestration
  - Auto-opens dashboard at http://localhost:15888
  - Full distributed tracing enabled

- **Launch SALT API Only** - For API-only debugging
  - Starts just the API (requires manual SQL Server)
  - Auto-opens Swagger at http://localhost:5000/swagger

- **Attach to SALT API** - Attach to running process

**VS Code Tasks:**
- `Ctrl+Shift+B` - Build solution
- `Ctrl+Shift+P` → "Tasks: Run Task" → "Start Aspire AppHost" - Start services
- `Ctrl+Shift+P` → "Tasks: Run Task" → "Open Aspire Dashboard" - Open dashboard
- `Ctrl+Shift+P` → "Tasks: Run Task" → "Open Swagger UI" - Open API docs
- `Ctrl+Shift+P` → "Tasks: Run Task" → "test" - Run all tests

#### Manual Debugging

1. Start Aspire AppHost: `dotnet run --project src/SALT.AppHost`
2. Open Aspire Dashboard: http://localhost:15888
3. Attach debugger to API process
4. Set breakpoints in controllers/services
5. View distributed traces in Aspire Dashboard

#### Aspire Dashboard Features

- **Resources Tab**: Monitor all containers (SQL Server, Redis, Azurite) and projects
- **Console Logs Tab**: Live logs from all services in one place
- **Structured Logs Tab**: Filter/search across entire system
- **Traces Tab**: Distributed tracing - follow requests through API → Tax Engine → Database
- **Metrics Tab**: Real-time CPU, memory, request counts

## 📦 Deployment

### Azure Resources

- **App Service** (P2v3): ASP.NET Core API
- **Azure SQL Database** (Premium P2): Production database
- **Azure Blob Storage**: File storage
- **Azure Redis**: Distributed cache
- **Application Insights**: Telemetry
- **Azure Quantum**: Q# execution (planned)

### Deploy to Azure

```bash
# Deploy infrastructure
az deployment group create \
  --resource-group rg-salt-prod \
  --template-file deployment/azure/main.bicep

# Deploy API
dotnet publish src/Api/SALT.Api -c Release
az webapp deploy --src-path ./publish
```

## 🛠️ Roadmap

### Phase 1: Foundation ✅ (Complete)
- [x] Aspire orchestration
- [x] Domain model
- [x] EF Core persistence
- [x] API endpoints

### Phase 2: Tax Engine (In Progress)
- [ ] 50-state rule set
- [ ] Apportionment calculations
- [ ] Nexus determination
- [ ] Tax calculation service

### Phase 3: Quantum Optimization (Planned)
- [ ] Q# solver integration
- [ ] Optimization problem compiler
- [ ] Quantum-in-the-loop orchestrator

### Phase 4: Angular UI (Planned)
- [ ] Chat interface
- [ ] SSE streaming
- [ ] Quantum trace visualization

### Phase 5: Intelligence (Planned)
- [ ] OCR document processing
- [ ] Legislative monitoring

## 📚 Documentation

- [Implementation Plan](c:/Users/wmcclellan001/.claude/plans/mutable-churning-sun.md)
- [Requirements](requiements.md)
- [Architecture](Multistate_Tax_Optimization_Architecture_QSharp_Required.md)

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

## 📄 License

Copyright © 2026. All rights reserved.

## 🙏 Acknowledgments

- Built with [.NET Aspire](https://learn.microsoft.com/en-us/dotnet/aspire/)
- Quantum computing with [Q# and Azure Quantum](https://azure.microsoft.com/en-us/products/quantum/)
- Tax rules based on state revenue department publications

---

**Status**: Phase 1 Complete | Active Development 🚧

For questions or support, please open an issue on GitHub.
