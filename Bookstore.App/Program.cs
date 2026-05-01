using Bookstore.Domain;
using Bookstore.Domain.Entities;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connString))
{
    throw new InvalidOperationException("Connection string 'DefaultConnection' is empty.");
}

builder.Services.AddDbContext<BookstoreDbContext>(options => options.UseSqlServer(connString));
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BookstoreDbContext>();
    await db.Database.MigrateAsync();
}

app.MapGet("/", async (BookstoreDbContext db) =>
{
    var booksCount = await db.Books.CountAsync();
    var genresCount = await db.Books.Select(x => x.Genre).Distinct().CountAsync();
    var totalStock = await db.Books.SumAsync(x => (int?)x.StockQuantity) ?? 0;

    return Results.Content(RenderLayout("Книгарня", RenderHomePage(booksCount, genresCount, totalStock)), "text/html; charset=utf-8");
});

app.MapGet("/api/books", async (
    BookstoreDbContext db,
    string? title,
    string? author,
    string? genre,
    decimal? minPrice,
    decimal? maxPrice,
    bool? inStock) =>
{
    var query = db.Books.AsNoTracking().AsQueryable();

    if (!string.IsNullOrWhiteSpace(title)) query = query.Where(x => x.Title.Contains(title));
    if (!string.IsNullOrWhiteSpace(author)) query = query.Where(x => x.AuthorFullName.Contains(author));
    if (!string.IsNullOrWhiteSpace(genre)) query = query.Where(x => x.Genre.Contains(genre));
    if (minPrice is not null) query = query.Where(x => x.SalePrice >= minPrice);
    if (maxPrice is not null) query = query.Where(x => x.SalePrice <= maxPrice);
    if (inStock == true) query = query.Where(x => x.StockQuantity > 0);

    var books = await query.OrderBy(x => x.Title).ToListAsync();
    return Results.Ok(books.Select(ToResponse));
});

app.MapGet("/api/books/{id:int}", async (BookstoreDbContext db, int id) =>
{
    var book = await db.Books.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
    return book is null ? Results.NotFound(new { message = "Книгу не знайдено." }) : Results.Ok(ToResponse(book));
});

app.MapPost("/api/books", async (BookstoreDbContext db, BookRequest request) =>
{
    var errors = ValidateBook(request);
    if (errors.Count > 0) return Results.BadRequest(new { message = "Перевірте дані книги.", errors });

    var book = request.ToBook();
    db.Books.Add(book);
    await db.SaveChangesAsync();

    return Results.Created($"/api/books/{book.Id}", ToResponse(book));
});

app.MapPut("/api/books/{id:int}", async (BookstoreDbContext db, int id, BookRequest request) =>
{
    var errors = ValidateBook(request);
    if (errors.Count > 0) return Results.BadRequest(new { message = "Перевірте дані книги.", errors });

    var book = await db.Books.FirstOrDefaultAsync(x => x.Id == id);
    if (book is null) return Results.NotFound(new { message = "Книгу не знайдено." });

    book.Title = request.Title.Trim();
    book.AuthorFullName = request.AuthorFullName.Trim();
    book.PublisherName = request.PublisherName.Trim();
    book.PageCount = request.PageCount;
    book.Genre = request.Genre.Trim();
    book.PublicationYear = request.PublicationYear;
    book.CostPrice = request.CostPrice;
    book.SalePrice = request.SalePrice;
    book.StockQuantity = request.StockQuantity;
    book.PreviousBookId = request.PreviousBookId;

    await db.SaveChangesAsync();
    return Results.Ok(ToResponse(book));
});

app.MapDelete("/api/books/{id:int}", async (BookstoreDbContext db, int id) =>
{
    var book = await db.Books.FirstOrDefaultAsync(x => x.Id == id);
    if (book is null) return Results.NotFound(new { message = "Книгу не знайдено." });

    db.Books.Remove(book);
    await db.SaveChangesAsync();
    return Results.Ok(new { message = "Книгу видалено.", id });
});

app.MapDelete("/api/books", async (BookstoreDbContext db) =>
{
    await db.BookPromotions.ExecuteDeleteAsync();
    await db.Reservations.ExecuteDeleteAsync();
    await db.WriteOffs.ExecuteDeleteAsync();
    await db.Sales.ExecuteDeleteAsync();
    await db.Books.ExecuteDeleteAsync();

    return Results.Ok(new { message = "Усі книги та пов'язані записи видалено." });
});

app.MapGet("/api/books/stats", async (BookstoreDbContext db) =>
{
    var stats = new
    {
        totalBooks = await db.Books.CountAsync(),
        totalStock = await db.Books.SumAsync(x => (int?)x.StockQuantity) ?? 0,
        averagePrice = await db.Books.AverageAsync(x => (decimal?)x.SalePrice) ?? 0,
        genres = await db.Books
            .AsNoTracking()
            .GroupBy(x => x.Genre)
            .Select(x => new { name = x.Key, count = x.Count() })
            .OrderByDescending(x => x.count)
            .ToListAsync()
    };

    return Results.Ok(stats);
});

app.Urls.Add("http://localhost:5000");
app.Urls.Add("https://localhost:5001");
Console.WriteLine("HTTP сервер запущено: http://localhost:5000");
Console.WriteLine("HTTPS сервер запущено: https://localhost:5001");
Console.WriteLine("JSON API: https://localhost:5001/api/books");

await app.RunAsync();

static BookResponse ToResponse(Book book) => new(
    book.Id,
    book.Title,
    book.AuthorFullName,
    book.PublisherName,
    book.PageCount,
    book.Genre,
    book.PublicationYear,
    book.CostPrice,
    book.SalePrice,
    book.StockQuantity,
    book.PreviousBookId,
    book.CreatedAt);

static List<string> ValidateBook(BookRequest request)
{
    var errors = new List<string>();

    if (string.IsNullOrWhiteSpace(request.Title)) errors.Add("Назва обов'язкова.");
    if (string.IsNullOrWhiteSpace(request.AuthorFullName)) errors.Add("Автор обов'язковий.");
    if (string.IsNullOrWhiteSpace(request.PublisherName)) errors.Add("Видавництво обов'язкове.");
    if (string.IsNullOrWhiteSpace(request.Genre)) errors.Add("Жанр обов'язковий.");
    if (request.PageCount <= 0) errors.Add("Кількість сторінок має бути більшою за 0.");
    if (request.PublicationYear is < 1400 or > 3000) errors.Add("Рік видання має бути в межах 1400-3000.");
    if (request.CostPrice < 0) errors.Add("Собівартість не може бути від'ємною.");
    if (request.SalePrice < 0) errors.Add("Ціна продажу не може бути від'ємною.");
    if (request.StockQuantity < 0) errors.Add("Кількість на складі не може бути від'ємною.");

    return errors;
}

static string RenderLayout(string title, string body) =>
    $$"""
    <!doctype html>
    <html lang="uk">
    <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>{{title}}</title>
        <style>
            :root {
                color-scheme: light;
                --ink: #17202a;
                --muted: #627080;
                --line: #dfe6ee;
                --panel: #ffffff;
                --bg: #f6f8fb;
                --brand: #0f766e;
                --accent: #b45309;
                --danger: #b42318;
            }
            * { box-sizing: border-box; }
            body {
                margin: 0;
                min-height: 100vh;
                font-family: Arial, Helvetica, sans-serif;
                color: var(--ink);
                background: var(--bg);
            }
            header {
                background: #fff;
                border-bottom: 1px solid var(--line);
            }
            .shell {
                width: min(1120px, calc(100% - 32px));
                margin: 0 auto;
            }
            .topbar {
                display: flex;
                align-items: center;
                justify-content: space-between;
                gap: 16px;
                padding: 18px 0;
            }
            .brand {
                font-size: 24px;
                font-weight: 700;
            }
            .api-link {
                color: var(--brand);
                font-weight: 700;
                text-decoration: none;
            }
            main { padding: 28px 0 44px; }
            h1 { margin: 0 0 8px; font-size: 34px; }
            p { color: var(--muted); line-height: 1.55; }
            .stats {
                display: grid;
                grid-template-columns: repeat(3, minmax(0, 1fr));
                gap: 12px;
                margin: 22px 0;
            }
            .stat, .panel {
                background: var(--panel);
                border: 1px solid var(--line);
                border-radius: 8px;
                box-shadow: 0 10px 30px rgba(23, 32, 42, 0.05);
            }
            .stat { padding: 18px; }
            .stat span {
                display: block;
                color: var(--muted);
                font-size: 13px;
                margin-bottom: 8px;
            }
            .stat strong { font-size: 28px; }
            .grid {
                display: grid;
                grid-template-columns: 340px 1fr;
                gap: 16px;
                align-items: start;
            }
            .panel { padding: 18px; }
            .panel h2 { margin: 0 0 14px; font-size: 20px; }
            label {
                display: block;
                color: var(--muted);
                font-size: 13px;
                margin: 11px 0 5px;
            }
            input {
                width: 100%;
                min-height: 38px;
                border: 1px solid var(--line);
                border-radius: 6px;
                padding: 8px 10px;
                font: inherit;
                background: #fff;
            }
            .row {
                display: grid;
                grid-template-columns: 1fr 1fr;
                gap: 10px;
            }
            button {
                min-height: 38px;
                border: 0;
                border-radius: 6px;
                padding: 8px 12px;
                font-weight: 700;
                cursor: pointer;
                background: var(--brand);
                color: #fff;
            }
            button.secondary { background: var(--accent); }
            button.danger { background: var(--danger); }
            .actions {
                display: flex;
                flex-wrap: wrap;
                gap: 8px;
                margin-top: 14px;
            }
            table {
                width: 100%;
                border-collapse: collapse;
                background: #fff;
                border-radius: 8px;
                overflow: hidden;
            }
            th, td {
                padding: 11px 10px;
                border-bottom: 1px solid var(--line);
                text-align: left;
                vertical-align: top;
                font-size: 14px;
            }
            th {
                color: var(--muted);
                font-size: 12px;
                text-transform: uppercase;
            }
            tr:last-child td { border-bottom: 0; }
            .empty {
                padding: 22px;
                color: var(--muted);
                text-align: center;
            }
            @media (max-width: 820px) {
                .stats, .grid { grid-template-columns: 1fr; }
                .topbar { align-items: flex-start; flex-direction: column; }
                table { display: block; overflow-x: auto; }
            }
        </style>
    </head>
    <body>
        <header>
            <div class="shell topbar">
                <div class="brand">Книгарня</div>
                <a class="api-link" href="/api/books">JSON API</a>
            </div>
        </header>
        <main class="shell">
            {{body}}
        </main>
    </body>
    </html>
    """;

static string RenderHomePage(int booksCount, int genresCount, int totalStock) =>
    $$"""
    <section>
        <h1>Облік книг</h1>
        <p>Легка сторінка для перегляду, фільтрації, додавання, оновлення та видалення книг через JSON endpoints.</p>
        <div class="stats">
            <div class="stat"><span>Книг у базі</span><strong id="booksCount">{{booksCount}}</strong></div>
            <div class="stat"><span>Жанрів</span><strong id="genresCount">{{genresCount}}</strong></div>
            <div class="stat"><span>На складі</span><strong id="totalStock">{{totalStock}}</strong></div>
        </div>
    </section>
    <section class="grid">
        <form class="panel" id="bookForm">
            <h2 id="formTitle">Нова книга</h2>
            <input type="hidden" id="bookId">
            <label for="title">Назва</label><input id="title" required>
            <label for="authorFullName">Автор</label><input id="authorFullName" required>
            <label for="publisherName">Видавництво</label><input id="publisherName" required>
            <div class="row">
                <div><label for="genre">Жанр</label><input id="genre" required></div>
                <div><label for="publicationYear">Рік</label><input id="publicationYear" type="number" min="1400" max="3000" required></div>
            </div>
            <div class="row">
                <div><label for="pageCount">Сторінки</label><input id="pageCount" type="number" min="1" required></div>
                <div><label for="stockQuantity">Склад</label><input id="stockQuantity" type="number" min="0" required></div>
            </div>
            <div class="row">
                <div><label for="costPrice">Собівартість</label><input id="costPrice" type="number" min="0" step="0.01" required></div>
                <div><label for="salePrice">Ціна</label><input id="salePrice" type="number" min="0" step="0.01" required></div>
            </div>
            <label for="previousBookId">ID попередньої книги</label><input id="previousBookId" type="number" min="1">
            <div class="actions">
                <button type="submit">Зберегти</button>
                <button type="button" class="secondary" id="resetForm">Очистити</button>
            </div>
        </form>
        <div class="panel">
            <h2>Асортимент</h2>
            <div class="row">
                <div><label for="filterTitle">Назва</label><input id="filterTitle"></div>
                <div><label for="filterAuthor">Автор</label><input id="filterAuthor"></div>
            </div>
            <div class="row">
                <div><label for="filterGenre">Жанр</label><input id="filterGenre"></div>
                <div><label for="filterMaxPrice">Макс. ціна</label><input id="filterMaxPrice" type="number" min="0" step="0.01"></div>
            </div>
            <div class="actions">
                <button type="button" id="applyFilters">Фільтрувати</button>
                <button type="button" class="secondary" id="clearFilters">Скинути</button>
                <button type="button" class="danger" id="deleteAll">Видалити всі</button>
            </div>
            <div id="booksTable" style="margin-top: 16px;"></div>
        </div>
    </section>
    <script>
        const form = document.querySelector("#bookForm");
        const tableHost = document.querySelector("#booksTable");
        const fields = ["title", "authorFullName", "publisherName", "pageCount", "genre", "publicationYear", "costPrice", "salePrice", "stockQuantity", "previousBookId"];

        async function loadBooks() {
            const params = new URLSearchParams();
            addParam(params, "title", document.querySelector("#filterTitle").value);
            addParam(params, "author", document.querySelector("#filterAuthor").value);
            addParam(params, "genre", document.querySelector("#filterGenre").value);
            addParam(params, "maxPrice", document.querySelector("#filterMaxPrice").value);
            const response = await fetch(`/api/books?${params}`);
            renderBooks(await response.json());
            await loadStats();
        }

        async function loadStats() {
            const response = await fetch("/api/books/stats");
            const stats = await response.json();
            document.querySelector("#booksCount").textContent = stats.totalBooks;
            document.querySelector("#genresCount").textContent = stats.genres.length;
            document.querySelector("#totalStock").textContent = stats.totalStock;
        }

        function addParam(params, name, value) {
            if (value && value.trim()) params.set(name, value.trim());
        }

        function renderBooks(books) {
            if (!books.length) {
                tableHost.innerHTML = `<div class="empty">Книг не знайдено.</div>`;
                return;
            }
            const rows = books.map(book => `
                <tr>
                    <td>${book.id}</td>
                    <td><strong>${escapeHtml(book.title)}</strong><br>${escapeHtml(book.authorFullName)}</td>
                    <td>${escapeHtml(book.genre)}<br>${book.publicationYear}</td>
                    <td>${book.stockQuantity}</td>
                    <td>${Number(book.salePrice).toFixed(2)}</td>
                    <td>
                        <button type="button" class="secondary" onclick='editBook(${JSON.stringify(book)})'>Ред.</button>
                        <button type="button" class="danger" onclick="deleteBook(${book.id})">Вид.</button>
                    </td>
                </tr>`).join("");
            tableHost.innerHTML = `<table><thead><tr><th>ID</th><th>Книга</th><th>Жанр/рік</th><th>Склад</th><th>Ціна</th><th>Дії</th></tr></thead><tbody>${rows}</tbody></table>`;
        }

        function readBookFromForm() {
            return {
                title: valueOf("title"),
                authorFullName: valueOf("authorFullName"),
                publisherName: valueOf("publisherName"),
                pageCount: numberOf("pageCount"),
                genre: valueOf("genre"),
                publicationYear: numberOf("publicationYear"),
                costPrice: numberOf("costPrice"),
                salePrice: numberOf("salePrice"),
                stockQuantity: numberOf("stockQuantity"),
                previousBookId: optionalNumberOf("previousBookId")
            };
        }

        function editBook(book) {
            document.querySelector("#formTitle").textContent = `Редагування #${book.id}`;
            document.querySelector("#bookId").value = book.id;
            fields.forEach(name => document.querySelector(`#${name}`).value = book[name] ?? "");
            window.scrollTo({ top: 0, behavior: "smooth" });
        }

        async function deleteBook(id) {
            if (!confirm(`Видалити книгу #${id}?`)) return;
            await fetch(`/api/books/${id}`, { method: "DELETE" });
            await loadBooks();
        }

        form.addEventListener("submit", async (event) => {
            event.preventDefault();
            const id = document.querySelector("#bookId").value;
            const response = await fetch(id ? `/api/books/${id}` : "/api/books", {
                method: id ? "PUT" : "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(readBookFromForm())
            });
            if (!response.ok) {
                const error = await response.json();
                alert((error.errors || [error.message]).join("\\n"));
                return;
            }
            resetForm();
            await loadBooks();
        });

        document.querySelector("#resetForm").addEventListener("click", resetForm);
        document.querySelector("#applyFilters").addEventListener("click", loadBooks);
        document.querySelector("#clearFilters").addEventListener("click", async () => {
            ["filterTitle", "filterAuthor", "filterGenre", "filterMaxPrice"].forEach(id => document.querySelector(`#${id}`).value = "");
            await loadBooks();
        });
        document.querySelector("#deleteAll").addEventListener("click", async () => {
            if (!confirm("Видалити всі книги?")) return;
            await fetch("/api/books", { method: "DELETE" });
            await loadBooks();
        });

        function resetForm() {
            form.reset();
            document.querySelector("#bookId").value = "";
            document.querySelector("#formTitle").textContent = "Нова книга";
        }
        function valueOf(id) { return document.querySelector(`#${id}`).value.trim(); }
        function numberOf(id) { return Number(document.querySelector(`#${id}`).value); }
        function optionalNumberOf(id) {
            const value = document.querySelector(`#${id}`).value;
            return value ? Number(value) : null;
        }
        function escapeHtml(value) {
            return String(value).replace(/[&<>"']/g, char => ({
                "&": "&amp;",
                "<": "&lt;",
                ">": "&gt;",
                '"': "&quot;",
                "'": "&#039;"
            }[char]));
        }
        loadBooks();
    </script>
    """;

public sealed record BookRequest(
    string Title,
    string AuthorFullName,
    string PublisherName,
    int PageCount,
    string Genre,
    int PublicationYear,
    decimal CostPrice,
    decimal SalePrice,
    int StockQuantity,
    int? PreviousBookId)
{
    public Book ToBook() => new()
    {
        Title = Title.Trim(),
        AuthorFullName = AuthorFullName.Trim(),
        PublisherName = PublisherName.Trim(),
        PageCount = PageCount,
        Genre = Genre.Trim(),
        PublicationYear = PublicationYear,
        CostPrice = CostPrice,
        SalePrice = SalePrice,
        StockQuantity = StockQuantity,
        PreviousBookId = PreviousBookId,
        CreatedAt = DateTime.UtcNow
    };
}

public sealed record BookResponse(
    int Id,
    string Title,
    string AuthorFullName,
    string PublisherName,
    int PageCount,
    string Genre,
    int PublicationYear,
    decimal CostPrice,
    decimal SalePrice,
    int StockQuantity,
    int? PreviousBookId,
    DateTime CreatedAt);
