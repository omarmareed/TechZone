# TechZone

TechZone is a local electronics store built with ASP.NET Core MVC, C#, Entity Framework Core and SQLite. Customers can browse products, ask the shopping assistant for advice and place orders. Administrators manage the catalog, inventory, discounts and orders.

The store displays prices in US dollars. All payments are simulated.

## Run the store on Windows

1. Install the .NET 8 SDK and Visual Studio with the **ASP.NET and web development** workload.
2. Clone the repository or extract the full ZIP archive into a writable folder.
3. Open `TechZone.sln`, select the **TechZone** HTTPS profile and press **Ctrl + F5**. The first build needs internet access to restore NuGet packages. If prompted, trust the local development certificate.
4. Open [https://localhost:7284](https://localhost:7284) if the browser does not open automatically. You can also run `Start.cmd` from the project folder.

On first startup, the application creates `TechZone.db`, initializes the tables, roles and demo accounts, and loads 30 products across five categories. Product images and the font are stored locally. No manual migrations or SQL Server Management Studio installation are required.

### Local demo accounts

| Role | Email | Password |
|---|---|---|
| Administrator | admin@techzone.test | `Admin!2027` |
| Customer | omar@techzone.test | `Shop!2027` |
| Second customer | maya@techzone.test | `Shop!2027` |

New accounts receive the Customer role. Administrators use the dashboard and cannot make purchases. To test two accounts at once, open a private browser window for the second account.

## Configure Ask Zone

Without an AI service, **Offline catalog search** uses local rules for a limited set of phrases. Configure a live service before the project demonstration.

1. Create a key in [Google AI Studio](https://aistudio.google.com/apikey) or use a compatible service approved by the instructor.
2. In Visual Studio, right-click the **TechZone** project in Solution Explorer and select **Manage User Secrets**.
3. Add the following section to your local secrets file. Replace the placeholder with your own key and preserve any existing settings. Keep credentials out of the repository and browser code.

```json
{
  "AI": {
    "Key": "YOUR_GEMINI_KEY"
  }
}
```

4. Save the file and restart the application. Open **Ask Zone**, leave **Simulate API failure** unchecked and ask `Laptop under $800 with 16 GB RAM`.
5. Press **F12**, open **Network**, select **Fetch/XHR** and send the question again. Select **Ask** and check that the response has HTTP status `200` and JSON field `"mode": "AI"`. The chat heading alone only confirms that the service is configured.

The server selects a Flash model automatically. To choose a specific model, add a `Model` field next to `Key` using a model available to your account. If a request returns `503`, check the failure simulation setting, API key, model availability, quota and network connection.

### How a request works

The browser sends the question to `POST /AI/Ask`. The MVC server sends the question and visible catalog data to the provider. The provider returns product IDs and the request type. The server validates the IDs and reads prices, specifications and stock from SQLite. It can report that a product is out of stock but excludes it from purchase recommendations.

### Optional local AI service

Start an instructor-approved service that supports the OpenAI Chat Completions format. Replace the `AI` section in User Secrets with the example below and adjust the endpoint and model. Keep the Gemini key separate from other providers.

```json
{
  "AI": {
    "Endpoint": "http://localhost:11434/v1/chat/completions",
    "Model": "YOUR_LOCAL_MODEL",
    "UseLocalEndpoint": true,
    "Key": ""
  }
}
```

## Seven additional features

1. **Conversation history.** Ask a question, close the page and reopen it with the same account. The assistant retains the last 50 exchanges for signed-in users and the last 20 questions for guests during their session. Product details reflect the current catalog. **Clear history** clears only the current user's history.
2. **Personalized recommendations.** Buy an iPhone 13 Pro and click the TechZone logo. When matches exist, **Recommended for you** appears below the home page banner. It shows up to three products from categories in your paid orders. It ranks categories by quantity purchased and favors prices close to the average unit price. It excludes canceled orders, previous purchases, hidden products and unavailable items. Recommendations work without an API key or an open chat window and disappear during searches and filtering.
3. **Add to cart from chat.** Select **Add to cart** on a recommendation. Try declining, then accepting. After confirmation, the server checks stock and adds one unit. Change the quantity in the cart.
4. **Multilingual chat.** Switch from **Auto** to English, Arabic or Hebrew. Ask for a laptop under $800 with 16 GB of RAM in each language. Product names and specifications retain the language used in the database. Enable live AI for free-form questions.
5. **Email notifications.** Open **Orders** and select **Email notifications** to preview purchase confirmations, status updates and cancellations. Each customer sees only their own messages. Addresses ending in `.test` always use local previews.
6. **Verified buyer reviews.** Open a purchased product from **Orders**, scroll to **Customer reviews**, choose a rating from 1 to 5 and write a comment. Each buyer can edit one review per purchased product. The review displays the buyer's first name publicly.
7. **Order cancellation.** Select **Cancel order** while an order is Pending or Processing. The store restores each item's stock once. Shipped orders cannot be canceled, and canceled orders cannot be reopened. If the customer has no remaining valid purchase of a product, the store removes their review. Order history retains the original order. Popularity counts quantities from successful payments.

## Optional SMTP delivery

The default email mode is **Local preview**. To enable delivery, use an SMTP provider that supports STARTTLS. Merge the `Mail` settings below into the same User Secrets file as your existing `AI` settings.

```json
{
  "AI": { "Key": "YOUR_GEMINI_KEY" },
  "Mail": {
    "Enabled": true,
    "Host": "smtp.example.org",
    "Port": 587,
    "From": "your-address@example.org",
    "User": "your-address@example.org",
    "Password": "YOUR_SMTP_PASSWORD"
  }
}
```

Restart the application and register a customer account using an email address you control. Only new messages enter the delivery queue. Keep the application running while it sends them. **Sent to SMTP** means the mail server accepted the message. Inbox delivery is separate. The application retries twice after a failed attempt, and the purchase remains recorded.

## Project demonstration

### Inspect the assistant

As a guest, open **Ask Zone** and use the Network panel described above. Try these questions.

| What to test | Question |
|---|---|
| Budget and specifications | Laptop under $800 with 16 GB RAM |
| Comparison | Compare iPhone 13 Pro and Galaxy S10 |
| Price | How much is the Lenovo Yoga 920? |
| Stock | Is the Oppo K1 in stock? |
| Missing information | What is the battery capacity of the MacBook Pro 14? |
| No matching products | Laptop under $5 |

Inspect the JSON request under **Payload** and the reply under **Response**. The provider call runs in `Services/Assistant.cs`, so the browser does not receive the API key. Enable **Simulate API failure**, send a question and verify that the request returns `503`. Continue browsing and complete a purchase, then turn the simulation off.

### Test the store

1. **Sessions and HTTP.** Open two product pages to populate **Recently viewed**. Sign in and locate the authentication cookie. Show a catalog GET request and an add-to-cart POST request.
2. **Checkout.** Change an item quantity and select **Checkout**. Try **Decline payment**, then **Approve payment**. Check order history and stock after each attempt. Use **Buy now** to purchase a single product while keeping the existing cart.
3. **Access control.** As the administrator, open **Dashboard** and mark an order as Shipped. Check the status from the buyer's account. Try opening `/Admin` as a customer. From another customer's account, request the buyer's order URL, such as `/Cart/Orders/1` if the order ID is 1. Both unauthorized requests should be denied.
4. **Catalog and discounts.** Add a product using `/images/78.webp` or an HTTPS image URL. Check the catalog count, hide the product and restore it. Try a discount longer than seven days. The server clock determines active prices. Demo discounts expire seven days after the start of the day the database was created.
5. **Concurrent purchases.** Set the Huawei MateBook X Pro stock to one unit. Open **Buy now** in two customer sessions and confirm both purchases. Only one should succeed. Sort by **Popularity** to see quantities sold through successful payments across all delivery statuses.

## Code guide

| Location | Responsibility |
|---|---|
| `Program.cs` | MVC, Identity, sessions and HTTPS |
| `Data/ShopDb.cs` | EF Core tables, relationships and indexes |
| `Data/Seed.cs`, `Data/catalog.txt` | Initial database records and catalog |
| `Models/Store.cs` | Data fields, validation and pricing |
| `ViewModels/Pages.cs` | Store page data |
| `Controllers/ShopController.cs` | Search, filters and sorting |
| `Controllers/CartController.cs` | Cart, payment confirmation, transactions and order history |
| `Controllers/AdminController.cs` | Products, categories, discounts, customers and orders |
| `Controllers/AccountController.cs` | Registration, sign-in and sign-out |
| `Controllers/AIController.cs`, `Services/Assistant.cs` | Chat, provider requests and product ID validation |
| `Views/Shared/` | Razor views and shared interface components |
| `wwwroot/` | Images, styles and JavaScript |

### Checkout and inventory

SQLite enforces a unique index on `CheckoutId` to prevent duplicate orders. The protected confirmation token includes the buyer's identity, quantities and prices and expires after 20 minutes. Within one transaction, the server rechecks prices and quantities and uses a conditional update to reduce stock. If the details change, the buyer must review the cart. Each order item preserves the product name and price at purchase time, so removing a product leaves earlier orders intact.

## Database maintenance and tests

- **Upgrade an existing installation.** Stop both copies of the application. Back up `TechZone.db` and its companion files next to `TechZone.csproj`. Copy them together into the new project folder before the first launch. Preserve any existing database you still need. Startup adds the new tables and retains earlier data.
- **Restore the initial catalog.** Stop the application, back up the database and its companion files outside the project, then move the originals out of the project folder. Restart to create a fresh database.
- **Run tests.** Use a separate disposable database. See [the testing guide](Tests/README.md) for automated checks and local SMTP testing.
- **Share the source.** Exclude local databases, credentials, `bin/`, `obj/` and `.vs/`. The project is intended for local use.

## Assets and references

- [DummyJSON products](https://dummyjson.com/products) and [product images](https://cdn.dummyjson.com/product-images/). Images are stored locally by product ID. Prices, inventory and configurations are examples for teaching.
- Manrope from Google Fonts, distributed under the [SIL Open Font License](wwwroot/OFL.txt).
- [Gemini API compatibility with OpenAI](https://ai.google.dev/gemini-api/docs/openai).
