# Reproducible checks

Run from the project directory with .NET 8 and Python 3. Use a fresh database per test. The checkout test changes stock, removes a product and creates paid orders. Each command below uses an isolated database. Stop any other instance on port 7284 first. In PowerShell, start the server for the store test.

```powershell
$env:ConnectionStrings__DefaultConnection = "Data Source=$([Guid]::NewGuid()).db"
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ASPNETCORE_URLS = "https://localhost:7284"
$env:AI__Key = ""
dotnet run --no-launch-profile
```

In another terminal in the same folder run `python Tests/check.py`. This covers catalog filtering, offline chat, 503, roles, order ownership, payment failure, duplicate simultaneous confirmations, competing customers, order status and preservation of old orders.

Stop the server with Ctrl+C. In the first PowerShell window start a fresh server for the mock API test.

```powershell
$env:ConnectionStrings__DefaultConnection = "Data Source=$([Guid]::NewGuid()).db"
$env:AI__Key = "local-check"
$env:AI__Model = "mock"
$env:AI__Endpoint = "http://127.0.0.1:8271/chat/completions"
dotnet run --no-launch-profile
```

Run `python Tests/mock.py` in the second terminal. It serves a local API double on port 8271. It sends invalid, duplicate and unavailable IDs and a fabricated price to test verification. No cloud key is used. The test client accepts a self-signed certificate on localhost only.

Close both terminals after the checks. These tests do not verify a third-party account, quota or model availability.

## Seven bonus features

Run in a fresh PowerShell in the project directory. Use a disposable database. The test starts a local SMTP receiver on 127.0.0.1 only. It uses no external mail service.

```powershell
$env:ConnectionStrings__DefaultConnection = "Data Source=$([Guid]::NewGuid()).db"
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ASPNETCORE_URLS = "https://localhost:7284"
$env:AI__Key = ""
$env:Mail__Enabled = "true"
$env:Mail__Host = "127.0.0.1"
$env:Mail__Port = "8422"
$env:Mail__StartTls = "false"
$env:Mail__From = "demo@localhost.test"
dotnet run --no-launch-profile
```

In another terminal run `python Tests/bonus.py`. Do not use the store concurrently during this test. It checks three-language search together with check.py, history isolation, personal suggestions, reviews, notifications, repeated confirmations and simultaneous cancellations. Test the chat confirmation in the browser as described in the Arabic walkthrough. Stop the server and close both terminals afterward.

## More store tests

Run python Tests/requirements.py with the same offline configuration as check.py on a separate fresh disposable database. It changes inventory, prices and visibility, tests checkout after those changes and verifies the catalog, order and sort behavior.

## Live AI check

Start the MVC project in Development with your own AI credentials configured through User Secrets. With the initial catalog, run python Tests/live.py. This optional test calls your configured provider twice through the store. It requires a working endpoint and available quota. A successful mock test does not verify live access.
