# SMTP Mail Shooter (ASP.NET Core MVC)

A small admin-only tool for sending HTML emails through a saved SMTP configuration. There is no registration page, no sent-mail history, and no email content storage.

## Pages

| Route | Purpose |
|---|---|
| `/Login` | Administrator sign-in |
| `/SendMail` | Compose and send an HTML email (rich editor, template picker) |
| `/Templates` | Create, edit, delete and browse reusable email templates (paginated) |
| `/Config` | Save the SMTP host, port, credentials and sender details |
| `/ChangePassword` | Optional: change the administrator password |

## Features

- Cookie-based administrator login with salted one-way password hashing.
- SMTP password encrypted at rest with ASP.NET Core Data Protection.
- Rich HTML editor ([Jodit](https://xdsoft.net/jodit/), MIT licensed) with an HTML source toggle.
- Email templates stored in the database, with a manage page, pagination, and five default templates seeded on first run.
- Warning before sending if `[placeholders]` are still in the message.
- Dates stored in UTC and displayed in IST through `DateTimeExtensions`.
- Database schema managed with EF Core migrations.
- Tailwind CSS v4 styling with a shadcn-style design system: reusable component classes and light/dark themes (see [Styling and theming](#styling-and-theming)).

## Requirements

- .NET SDK matching the project's `TargetFramework` (currently `net9.0`).
- SQL Server (Express is fine).
- SMTP credentials for an account that is allowed to send mail.
- EF Core tools: `dotnet tool install --global dotnet-ef`
- Node.js 20 or newer (with npm). It is only used to build the CSS; the running app does not need Node.

## Quick start

1. Set the connection string in `appsettings.json`, or override it with an environment variable:

   ```powershell
   $env:ConnectionStrings__DefaultConnection="Server=YOUR_SQL_SERVER;Database=SmtpMailShooter;User Id=APP_USER;Password=...;Encrypt=True;TrustServerCertificate=False"
   ```

2. Restore packages and create the first migration (only needed once, before the first run):

   ```powershell
   dotnet restore
   dotnet ef migrations add InitialCreate
   ```

3. Install the CSS tooling (once) and build the stylesheet:

   ```powershell
   npm install
   npm run css:build
   ```

   `dotnet build` also runs `npm run css:build` automatically through the `TailwindBuild` target in the `.csproj` (see [Build integration](#build-integration)).

4. Run the app:

   ```powershell
   dotnet run
   ```

On startup the app applies pending migrations (`Database.MigrateAsync()`), then seeds data only when the tables are empty.

### Development workflow

Run the Tailwind watcher in a second terminal so CSS is rebuilt as you edit views or `Styles/app.css`:

```powershell
npm run css:watch
dotnet watch
```

## Styling and theming

Styling uses [Tailwind CSS v4](https://tailwindcss.com/) with its standalone CLI (`@tailwindcss/cli`). There is no shadcn/ui dependency; the design tokens and component names follow the same conventions.

| File | Role |
|---|---|
| `Styles/app.css` | **Edit this.** Tailwind entry file: theme tokens, base styles and component classes |
| `wwwroot/css/app.css` | **Generated** by `npm run css:build`. Do not edit by hand |
| `wwwroot/js/site.js` | Light/dark toggle and mobile menu |
| `package.json` | `css:build` (minified) and `css:watch` scripts |
| `SmtpMailShooter.csproj` | Contains the `TailwindBuild` target that runs the CSS build before `dotnet build` |

### Build integration

The `.csproj` contains this target, just before the closing `</Project>` tag:

```xml
<Target Name="TailwindBuild" BeforeTargets="BeforeBuild" Condition="'$(SkipTailwind)' != 'true'">
  <Exec Command="npm install" WorkingDirectory="$(MSBuildProjectDirectory)" Condition="!Exists('$(MSBuildProjectDirectory)/node_modules')" />
  <Exec Command="npm run css:build" WorkingDirectory="$(MSBuildProjectDirectory)" />
</Target>
```

Before each build it runs `npm install` (only when `node_modules` is missing) and then `npm run css:build`. To skip it, for example on a machine without Node:

```powershell
dotnet build -p:SkipTailwind=true
```

The `Styles/app.css` source does not need to be published, so there is no need to mark it as `Content`. Keep `package.json` in lowercase: npm on Linux build servers looks for exactly that name.

Either commit `wwwroot/css/app.css`, or make sure your build server has Node.js 20+ so it can be generated there. Add `node_modules/` to `.gitignore`.

### Colors and themes

Colors are CSS variables defined at the top of `Styles/app.css`: light values in `:root`, dark values in `.dark`. Names follow shadcn: `background`, `foreground`, `card`, `popover`, `primary`, `secondary`, `muted`, `accent`, `destructive`, `success`, `warning`, `border`, `input`, `ring`, plus `--radius`.

They are exposed as Tailwind utilities, for example `bg-primary`, `text-muted-foreground`, `border-border`, `bg-destructive/10`. To re-brand the app, change `--primary` (and `--ring`) in both blocks.

Dark mode works through a `dark` class on `<html>`:

- An inline script in `_Layout.cshtml` sets the theme before first paint, so there is no flash.
- The toggle button in the top bar switches themes and stores the choice in `localStorage`.
- Until a choice is made, the theme follows the operating system setting.
- Use `dark:` variants in views as usual, for example `dark:bg-background`.

### Component classes

| Group | Classes |
|---|---|
| Buttons | `btn` + `btn-primary`, `btn-secondary`, `btn-outline`, `btn-ghost`, `btn-destructive`, `btn-destructive-soft`; sizes `btn-sm`, `btn-lg`, `btn-icon`, `btn-block` |
| Forms | `input` (for `input`, `select`, `textarea`), `label`, `field`, `field-hint`, `field-error`, `checkbox`, `check-row`, `form-stack`, `form-grid`, `form-actions` |
| Card | `card`, `card-header`, `card-title`, `card-description`, `card-body`, `card-footer` |
| Table | `table-wrap`, `table` |
| Feedback | `alert` + `alert-success`, `alert-error`, `alert-warning`, `alert-info`; `badge` + `badge-primary`, `badge-secondary`, `badge-success`, `badge-warning`, `badge-destructive`, `badge-outline` |
| Navigation | `topbar`, `nav-link`, `pager`, `pagination`, `page-link` (with `.active` and `.disabled`) |
| Page | `container-page`, `page-header`, `eyebrow`, `page-title`, `page-description`, `link` |

ASP.NET Core validation classes (`input-validation-error`, `validation-summary-errors`) are styled automatically.

Typical form field:

```html
<div class="field">
    <label asp-for="Host" class="label">SMTP host</label>
    <input asp-for="Host" class="input" />
    <span asp-validation-for="Host" class="field-error"></span>
</div>
<button type="submit" class="btn btn-primary">Save</button>
```

To add a new component, put it in the `@layer components` section of `Styles/app.css` and use `@apply` with the token-based utilities, so it works in both themes automatically.

### Editor (Jodit) theme

Tailwind's reset removes default list, heading and link styles, so `Styles/app.css` restores them inside `.jodit-wysiwyg`. The dark editor uses a custom Jodit theme named `app-dark` (section 6 of `Styles/app.css`), built from the same tokens as the site and switched live with the theme toggle. Jodit's own `dark` theme is not used.

If a part of the editor looks wrong in dark mode, inspect it in the browser and add an override under `.jodit_theme_app-dark` in that section.

## Default administrator

If no administrator exists, the app creates one automatically:

| Username | Password |
|---|---|
| `admin` | `Admin@12345` |

**Change this password immediately after the first login** using the *Change Password* link in the navigation bar. Nothing forces the change, so anyone who knows the default can sign in until you do. Once the admin row exists, the seeding code never runs again and never resets the password.

## Adding a database change

1. Change the model (or `AppDbContext`).
2. Create a migration:

   ```powershell
   dotnet ef migrations add DescribeTheChange
   ```

3. Start the app, which applies it automatically.

Commit the generated `Migrations` folder and include it when you publish; the app cannot create or update the schema without it.

If your hosting login does not have rights to create or alter tables, remove `MigrateAsync()` from `Program.cs` and apply changes with a script instead:

```powershell
dotnet ef migrations script --idempotent -o update.sql
```

## Data Protection keys

Data Protection keys are stored in the `DataProtectionKeys` table of the same database (`PersistKeysToDbContext`), so they survive restarts and redeployments on shared or managed hosting.

- Never delete rows from `DataProtectionKeys`. Old keys are needed to decrypt older data, and new keys are added about every 90 days.
- Back up the whole database; the keys live in it.
- Do not change `SetApplicationName("OrionLegals.SmtpMailShooter")` after data exists, or stored values will stop decrypting.
- The keys are stored unencrypted in the database (the log shows a "No XML encryptor configured" warning). Anyone with a full database backup can therefore decrypt the saved SMTP password. If your host allows installing a certificate, add `.ProtectKeysWithCertificate(...)` to close that gap.
- After switching key storage, clear old browser cookies once. Existing antiforgery and login cookies were encrypted with keys that no longer exist.

If the key ring is ever lost, saved SMTP passwords cannot be decrypted. Re-enter the password on the *Config* page.

## Deployment notes

- Publish with HTTPS enforced. The authentication cookie is marked `Secure`, so login will not work over plain `http://` outside Development.
- Set `AllowedHosts` in `appsettings.json` to your real domain instead of `*`.
- If the app runs under a sub-path (for example `/smtp`), set the PathBase consistently in deployment configuration or IIS before routing.
- Keep real connection strings and secrets out of source control; use environment variables or your host's secret store.
- Make sure `wwwroot/css/app.css` is built before publishing (the MSBuild target does this when Node.js is available).

## Recommended before production

Already in place: rate limiting on `POST /Login` (5 attempts per minute per IP) and basic security headers (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`). Still open:

- Behind a proxy, configure forwarded headers so the login rate limiter sees the real client IP.
- A connect/send timeout on the SMTP client (for example `new SmtpClient { Timeout = 20_000 }`).
- A `Views/Shared/Error.cshtml` view for `ErrorController`.
- Re-enable `Cache-Control: no-store` in `Program.cs` (currently commented out) if pages containing email content must not be cached by browsers.
- Outbound recipient policies or rate limits at the application, network, or SMTP provider level.

## Privacy and security notes

- Login password: one-way salted hash, never reversible encryption.
- SMTP password: Data Protection encryption at rest.
- Email subject, body, recipients and sent-mail history are never written to the database or application logs. Email templates are stored, since they are reusable content.
- Hosting, IIS or proxy infrastructure may keep its own access logs, and the SMTP provider may keep delivery logs. Review those if the privacy requirement extends to recipient addresses or request metadata.
- The composer accepts trusted HTML. Do not add an in-app preview of untrusted HTML or fetch remote HTML without sanitization and SSRF protections.
- The Jodit editor is loaded from the jsDelivr CDN. For production, pin an exact version (for example `jodit@4.x.y`) or self-host the files under `wwwroot/lib/jodit/`.

## Folder structure

```
SmtpMailShooter/
├── Controllers/
│   ├── AccountController.cs
│   ├── ConfigController.cs
│   ├── ErrorController.cs
│   ├── MailController.cs
│   └── TemplatesController.cs
├── Data/
│   └── AppDbContext.cs
├── Helpers/
│   └── DateTimeExtensions.cs
├── Migrations/                      (generated; commit this folder)
├── Models/
│   ├── AdminUser.cs
│   ├── EmailTemplate.cs
│   └── SmtpConfiguration.cs
├── Services/
│   ├── SmtpCredentialProtector.cs
│   └── SmtpEmailSender.cs
├── Styles/
│   └── app.css                      (Tailwind source: tokens + components)
├── ViewModels/
│   ├── ChangePasswordViewModel.cs
│   ├── EmailTemplateViewModel.cs
│   ├── LoginViewModel.cs
│   ├── SendMailViewModel.cs
│   ├── SmtpConfigViewModel.cs
│   └── TemplateListViewModel.cs
├── Views/
│   ├── Account/
│   │   ├── ChangePassword.cshtml
│   │   └── Login.cshtml
│   ├── Config/Index.cshtml
│   ├── Mail/Index.cshtml
│   ├── Shared/
│   │   ├── _JoditScripts.cshtml
│   │   └── _Layout.cshtml
│   ├── Templates/
│   │   ├── Form.cshtml
│   │   └── Index.cshtml
│   └── _ViewImports.cshtml
├── wwwroot/
│   ├── css/app.css                  (generated by Tailwind; do not edit)
│   └── js/site.js                   (theme toggle, mobile menu)
├── package.json                     (css:build / css:watch)
├── Program.cs
├── appsettings.json
└── SmtpMailShooter.csproj           (includes the TailwindBuild target)
```