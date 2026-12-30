using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using TeamSplit;
using TeamSplit.Api;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ - ";
    options.SingleLine = true;
    options.IncludeScopes = false;
    options.UseUtcTimestamp = true;
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddScoped<ITeamSplitter, TeamSplitter>();

var databaseUrl = builder.Configuration["DATABASE_URL"]
    ?? throw new InvalidOperationException("DATABASE_URL not configured");

var connectionString = DatabaseConnection.FromUrl(databaseUrl);

builder.Services.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(connectionString));

var googleClientId = builder.Configuration["GOOGLE_CLIENT_ID"]
    ?? throw new InvalidOperationException("GOOGLE_CLIENT_ID not configured");

var startupLogger = LoggerFactory.Create(logging => logging.AddSimpleConsole()).CreateLogger("Startup");
var authSigningKey = AuthTokenService.ResolveSigningKey(builder.Configuration, startupLogger);

builder.Services.AddSingleton(new AuthTokenService(authSigningKey));

builder.Services.AddAuthentication(AuthTokenService.AppScheme)
    // Long-lived session tokens issued by this API.
    .AddJwtBearer(AuthTokenService.AppScheme, options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = AuthTokenService.Issuer,
            ValidAudience = AuthTokenService.Audience,
            IssuerSigningKey = authSigningKey,
            ValidateIssuerSigningKey = true,
        };
    })
    // Google ID tokens, only accepted by the /auth/google exchange endpoint.
    .AddJwtBearer(AuthTokenService.GoogleScheme, options =>
    {
        options.Authority = "https://accounts.google.com";
        options.Audience = googleClientId;
        options.MapInboundClaims = false;
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            // In local dev the frontend may run on an Aspire-assigned port, so allow any localhost origin.
            policy.SetIsOriginAllowed(origin => new Uri(origin).Host == "localhost");
        }
        else
        {
            policy.WithOrigins("https://teamsplit.onrender.com");
        }

        policy.WithMethods("GET", "POST", "PUT", "DELETE").AllowAnyHeader();
    });
});

builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Database");
    await DatabaseInitializer.InitializeAsync(db, logger);
}

app.UseExceptionHandler();

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedProto
});

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapOpenApi();
app.MapScalarApiReference();

// Exchanges a verified Google ID token for a 30-day session token.
app.MapPost("/auth/google", async (HttpContext ctx, AuthTokenService tokens) =>
{
    var result = await ctx.AuthenticateAsync(AuthTokenService.GoogleScheme);
    return result.Succeeded && result.Principal is not null
        ? Results.Ok(new AuthResponse(tokens.CreateToken(result.Principal)))
        : Results.Unauthorized();
});

app.MapGet("/players", async (AppDbContext db, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirst("sub")!.Value;
    var players = await db.Players
        .Where(p => p.UserId == userId)
        .OrderBy(p => p.Name)
        .ToListAsync();
    return players.Select(p => new PlayerResponse(p.Name, p.EffectiveLevel, p.Level, p.LevelAdjust, p.Labels));
}).RequireAuthorization();

app.MapGet("/players/{name}", async (string name, AppDbContext db, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirst("sub")!.Value;
    var player = await db.Players.FindAsync(userId, name);
    return player is null
        ? Results.NotFound()
        : Results.Ok(new PlayerResponse(player.Name, player.EffectiveLevel, player.Level, player.LevelAdjust, player.Labels));
}).RequireAuthorization();

app.MapPost("/players", async (CreatePlayerRequest request, AppDbContext db, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirst("sub")!.Value;
    if (await db.Players.AnyAsync(p => p.UserId == userId && p.Name == request.Name))
        return Results.Conflict();

    if (!await db.Users.AnyAsync(u => u.Id == userId))
    {
        var email = ctx.User.FindFirst("email")?.Value ?? "";
        var name = ctx.User.FindFirst("name")?.Value ?? email;
        db.Users.Add(new UserEntity { Id = userId, Email = email, Name = name });
    }

    var entity = new PlayerEntity
    {
        UserId = userId,
        Name = request.Name,
        Level = request.Level,
        Labels = PlayerLabels.Normalize(request.Labels)
    };

    db.Players.Add(entity);
    await db.SaveChangesAsync();
    return Results.Created(
        $"/players/{entity.Name}",
        new PlayerResponse(entity.Name, entity.EffectiveLevel, entity.Level, entity.LevelAdjust, entity.Labels));
}).RequireAuthorization();

app.MapPut("/players/{name}", async (string name, UpdatePlayerRequest request, AppDbContext db, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirst("sub")!.Value;
    var player = await db.Players.FindAsync(userId, name);
    if (player is null) return Results.NotFound();

    // The UI edits the effective level; keep the accumulated adjustment so
    // affected players remain identifiable.
    player.Level = request.Level - player.LevelAdjust;
    player.Labels = PlayerLabels.Normalize(request.Labels);
    await db.SaveChangesAsync();
    return Results.Ok(new PlayerResponse(player.Name, player.EffectiveLevel, player.Level, player.LevelAdjust, player.Labels));
}).RequireAuthorization();

app.MapDelete("/players/{name}", async (string name, AppDbContext db, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirst("sub")!.Value;
    var player = await db.Players.FindAsync(userId, name);
    if (player is null) return Results.NotFound();

    db.Players.Remove(player);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization();

app.MapPost("/players/split", async (ITeamSplitter teamSplitter, AppDbContext db, HttpContext ctx,
    [FromBody] SplitRequest request) =>
{
    var userId = ctx.User.FindFirst("sub")!.Value;
    var playerEntities = await db.Players
        .Where(p => p.UserId == userId && request.Players.Contains(p.Name))
        .ToListAsync();

    var players = playerEntities
        .Select(p => new Player
        {
            Name = p.Name,
            Level = p.EffectiveLevel,
            Labels = [.. p.Labels]
        })
        .ToHashSet();

    SplitOutcome outcome = teamSplitter.Split(players);
    List<string> team1 = [.. outcome.Versus.Team1.Players.Select(p => p.Name).OrderBy(p => p)];
    List<string> team2 = [.. outcome.Versus.Team2.Players.Select(p => p.Name).OrderBy(p => p)];

    var match = new MatchEntity
    {
        UserId = userId,
        Date = request.Date ?? DateOnly.FromDateTime(DateTime.UtcNow),
        Team1 = team1,
        Team2 = team2
    };
    db.Matches.Add(match);
    await db.SaveChangesAsync();

    return new VersusResponse(
        match.Id,
        new TeamResponse(team1),
        new TeamResponse(team2),
        outcome.ViolatedLabels
    );
}).RequireAuthorization();

app.MapGet("/matches", async (AppDbContext db, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirst("sub")!.Value;
    var matches = await db.Matches
        .Where(m => m.UserId == userId)
        .OrderByDescending(m => m.Date)
        .ThenByDescending(m => m.Id)
        .ToListAsync();

    return matches.Select(m => new MatchResponse(
        m.Id, m.Date, m.Team1, m.Team2, m.Team1Goals, m.Team2Goals, m.UsedForLevelCalculation));
}).RequireAuthorization();

app.MapPut("/matches/{id}/result", async (int id, UpdateMatchResultRequest request,
    AppDbContext db, HttpContext ctx) =>
{
    if (request.Team1Goals is < 0 || request.Team2Goals is < 0)
        return Results.Problem(
            detail: "Los goles deben ser números enteros mayores o iguales que 0.",
            statusCode: StatusCodes.Status400BadRequest,
            title: "Resultado inválido");

    if (request.Team1Goals.HasValue != request.Team2Goals.HasValue)
        return Results.Problem(
            detail: "Indica los goles de ambos equipos o deja ambas cajas vacías.",
            statusCode: StatusCodes.Status400BadRequest,
            title: "Resultado inválido");

    var userId = ctx.User.FindFirst("sub")!.Value;
    var match = await db.Matches.FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);
    if (match is null) return Results.NotFound();

    match.Team1Goals = request.Team1Goals;
    match.Team2Goals = request.Team2Goals;

    await ApplyLevelAdjustmentsAsync(db, userId);
    await db.SaveChangesAsync();

    return Results.Ok(new MatchResponse(
        match.Id, match.Date, match.Team1, match.Team2, match.Team1Goals, match.Team2Goals,
        match.UsedForLevelCalculation));
}).RequireAuthorization();

app.MapPut("/matches/{id}/date", async (int id, UpdateMatchDateRequest request,
    AppDbContext db, HttpContext ctx) =>
{
    if (request.Date is null
        || !DateOnly.TryParseExact(request.Date, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
    {
        return Results.Problem(
            detail: "La fecha debe tener el formato yyyy-MM-dd.",
            statusCode: StatusCodes.Status400BadRequest,
            title: "Fecha inválida");
    }

    var userId = ctx.User.FindFirst("sub")!.Value;
    var match = await db.Matches.FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);
    if (match is null) return Results.NotFound();

    match.Date = date;
    await db.SaveChangesAsync();

    return Results.Ok(new MatchResponse(
        match.Id, match.Date, match.Team1, match.Team2, match.Team1Goals, match.Team2Goals,
        match.UsedForLevelCalculation));
}).RequireAuthorization();

// Manually overrides UsedForLevelCalculation without recalculating levels right now:
// used matches are skipped by future level adjustments, unused ones become eligible
// again the next time a match result is saved.
app.MapPut("/matches/{id}/level-usage", async (int id, UpdateMatchLevelUsageRequest request,
    AppDbContext db, HttpContext ctx) =>
{
    if (request.UsedForLevelCalculation is null)
    {
        return Results.Problem(
            detail: "Indica si el partido se usa para el cálculo de niveles.",
            statusCode: StatusCodes.Status400BadRequest,
            title: "Valor inválido");
    }

    var userId = ctx.User.FindFirst("sub")!.Value;
    var match = await db.Matches.FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);
    if (match is null) return Results.NotFound();

    match.UsedForLevelCalculation = request.UsedForLevelCalculation.Value;
    await db.SaveChangesAsync();

    return Results.Ok(new MatchResponse(
        match.Id, match.Date, match.Team1, match.Team2, match.Team1Goals, match.Team2Goals,
        match.UsedForLevelCalculation));
}).RequireAuthorization();

app.MapDelete("/matches/{id}", async (int id, AppDbContext db, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirst("sub")!.Value;
    var match = await db.Matches.FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);
    if (match is null) return Results.NotFound();

    db.Matches.Remove(match);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization();

// Called when a match result is entered or updated: adjusts levels from streaks
// in unused finished matches and marks the consumed matches as used. Everything
// is persisted together by the caller's SaveChangesAsync.
async Task ApplyLevelAdjustmentsAsync(AppDbContext db, string userId)
{
    // Load unused matches without filtering on goals in SQL: the match being
    // edited has not been saved yet, so its in-memory result must be included
    // (or excluded when the result is being cleared).
    var candidates = await db.Matches
        .Where(m => m.UserId == userId && !m.UsedForLevelCalculation)
        .OrderBy(m => m.Date)
        .ThenBy(m => m.Id)
        .ToListAsync();

    var adjustment = LevelAdjuster.Calculate(candidates
        .Where(m => m.Team1Goals.HasValue && m.Team2Goals.HasValue)
        .Select(m => new LevelMatch(
            m.Id, m.Date, m.Team1, m.Team2, m.Team1Goals!.Value, m.Team2Goals!.Value)));

    if (adjustment.LevelChanges.Count == 0) return;

    var names = adjustment.LevelChanges.Keys.ToList();
    var players = await db.Players
        .Where(p => p.UserId == userId && names.Contains(p.Name))
        .ToListAsync();
    foreach (var player in players)
        player.LevelAdjust += adjustment.LevelChanges[player.Name];

    var usedIds = adjustment.UsedMatchIds.ToList();
    var usedMatches = await db.Matches
        .Where(m => m.UserId == userId && usedIds.Contains(m.Id))
        .ToListAsync();
    foreach (var used in usedMatches)
        used.UsedForLevelCalculation = true;
}

app.Run();
