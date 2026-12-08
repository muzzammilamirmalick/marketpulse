# Deploying MarketPulse to Azure

This is the plan for running MarketPulse on Azure App Service with Azure Database for PostgreSQL.
Nothing here has been run yet. Each step uses the Azure CLI (`az`).

## What gets created

| Resource | Tier | Why |
| --- | --- | --- |
| Resource group `marketpulse-rg` | n/a | Keeps everything together so it is easy to delete |
| PostgreSQL Flexible Server `marketpulse-db` | Burstable B1ms | Smallest tier, enough for a demo |
| App Service plan `marketpulse-plan` | Linux B1 | Cheapest tier that supports Always On, which the background job needs |
| Web App `marketpulse-<yourname>` | .NET 10 | Serves the API and the built React app from one place |

Check current prices in the Azure pricing calculator before creating anything. Stop or delete the resources when you are not using them.

## Steps

### 1. Sign in and pick names

```bash
az login
RG=marketpulse-rg
LOCATION=eastus
DB=marketpulse-db-<yourname>
APP=marketpulse-<yourname>
DB_ADMIN=mpadmin
DB_PASSWORD='<generate a long random password and keep it in a password manager>'
```

### 2. Resource group

```bash
az group create --name $RG --location $LOCATION
```

### 3. PostgreSQL

```bash
az postgres flexible-server create \
  --resource-group $RG --name $DB --location $LOCATION \
  --tier Burstable --sku-name Standard_B1ms --storage-size 32 --version 17 \
  --admin-user $DB_ADMIN --admin-password "$DB_PASSWORD" \
  --public-access 0.0.0.0

az postgres flexible-server db create --resource-group $RG --server-name $DB --database-name marketpulse
```

`--public-access 0.0.0.0` only lets other Azure services connect, not the whole internet.

### 4. App Service

```bash
az appservice plan create --resource-group $RG --name marketpulse-plan --is-linux --sku B1

az webapp create --resource-group $RG --plan marketpulse-plan --name $APP --runtime "DOTNETCORE:10.0"

# Keep the app awake so the background job keeps running, and force HTTPS.
az webapp config set --resource-group $RG --name $APP --always-on true
az webapp update --resource-group $RG --name $APP --https-only true
```

Run a single instance. The background job runs inside the web app, so two instances would both fetch data.

### 5. Settings and secrets

Secrets go in App Service settings, never in the repo. Double underscores stand for the `:` in config names.

```bash
az webapp config connection-string set --resource-group $RG --name $APP \
  --connection-string-type PostgreSQL \
  --settings Default="Host=$DB.postgres.database.azure.com;Database=marketpulse;Username=$DB_ADMIN;Password=$DB_PASSWORD;Ssl Mode=Require"
```

For the public portfolio site, keep the sample data so the "Try the demo" button works, and cap Claude calls:

```bash
az webapp config appsettings set --resource-group $RG --name $APP --settings \
  MarketData__Provider=Fake \
  Scoring__MaxAiCallsPerHour=30 \
  Anthropic__ApiKey='<your Anthropic key>'
```

Leave out the Anthropic line and the site uses the saved sample scores, at no cost. With the key set, at most 30 Claude calls an hour are made, and the saved scores cover the rest.

To track real stocks instead, set `MarketData__Provider=AlphaVantage`, `MarketData__AlphaVantageApiKey` and `MarketData__RefreshMinutes=360`. The demo button turns itself off in that mode, because the demo only uses made-up companies.

Optional email alerts:

```bash
az webapp config appsettings set --resource-group $RG --name $APP --settings \
  Alerts__SmtpHost=smtp.sendgrid.net Alerts__SmtpPort=587 \
  Alerts__SmtpUser=apikey Alerts__SmtpPassword='<SendGrid key>' \
  Alerts__FromAddress='alerts@yourdomain.com'
```

### 6. Build and deploy

```bash
cd frontend && npm ci && npm run build && cd ..        # writes the React app into the API's wwwroot
dotnet publish backend/MarketPulse.Api -c Release -o publish
cd publish && zip -r ../marketpulse.zip . && cd ..
az webapp deploy --resource-group $RG --name $APP --src-path marketpulse.zip --type zip
```

The app applies database migrations when it starts, so the tables are created on the first run.

### 7. Check it

```bash
az webapp browse --resource-group $RG --name $APP
az webapp log tail --resource-group $RG --name $APP
```

Register an account, add a ticker, and watch the log for the background job.

## Later improvements

- Deploy from GitHub Actions with OpenID Connect, so no publish password is stored in GitHub.
- Move secrets into Azure Key Vault and reference them from App Service settings.
- Use a managed identity for the database instead of a password.

## Tearing it down

```bash
az group delete --name $RG
```
