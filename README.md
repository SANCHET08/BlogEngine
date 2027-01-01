# BlogEngine | Local college demo

Use the .NET 10 SDK and SQL Server Express. In SSMS connect to localhost\SQLEXPRESS with Windows authentication and run Database/setup.sql once. This creates BlogDB and dbo.Articles if missing and adds nullable AuthorName without assigning older posts. Only admins can change unassigned posts. If you use another SQL instance, update BlogConnection in appsettings.Development.json. Do not use BlogEngineDatabase.sql for setup. That older script resets view counts.

From the folder containing BlogEngine.csproj in a Windows terminal, run these commands one at a time.

    dotnet restore
    dotnet run -- --account student Writer
    dotnet run -- --account editor Admin
    dotnet run --launch-profile http

Enter a different password of at least 10 characters at each hidden prompt. Use unique usernames of 1 to 50 letters, numbers, underscores or hyphens. Reusing an account name replaces its password and role. The local setup command stores password hashes and roles in .NET development user secrets outside the source. Create accounts only once per Windows user. Keep this demo on localhost.

Open http://localhost:5093 and sign in as student. Choose Write. Enter a title (5 to 200 characters), content (at least 50 characters) and a category (up to 100 characters). Publish. If exact lines match, revise them or choose Publish after review. No administrator approval is needed. Check the homepage in a private window. Sign in as editor to manage all articles. Keep the same usernames to retain ownership.

## Writer studio

Use Database/setup.sql even on a pre-existing BlogDB if AuthorName is missing. Restart from this new directory after stopping the previous server. Existing development accounts are reused under the same Windows user.

Sign in and open My articles. Customize my blog previews Paper, Journal or Midnight using AngularJS 1.8.3 from cdnjs with a plain JS fallback for offline demos. Save layout applies it to your public page and articles. Settings live in %LOCALAPPDATA%/BlogEngine/themes.json on this server. After publishing, follow View my blog or click a byline. The writer URL uses your visible account name, so choose a public nickname. A public page requires at least one attributed article.

Views count requests, including refreshes. The admin dashboard covers all publications. Download articles creates a JSON snapshot of the posts visible in your dashboard, including their text, author, category, date and view count. This is not a database restore file or account backup. No tracking or advertising integration is needed.
