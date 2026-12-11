using QuestWorlds.Contest;
using QuestWorlds.DiceRoller;
using QuestWorlds.Outcome;
using QuestWorlds.Resolution;
using QuestWorlds.Session;
using QuestWorlds.Web;
using QuestWorlds.Web.Hubs;

var builder = WebApplication.CreateBuilder(args);

// Choosing a store is the host's job, and a host that forgets should find out at startup rather
// than on the first hub call, mid-game. Validation names the missing IAmASessionStore (ADR-0008 D3).
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateOnBuild = true;
    options.ValidateScopes = true;
});

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddSignalR();

// Register QuestWorlds modules
builder.Services.AddSessionModule();

// Which store, and where its database lives, is a deployment decision — so it is made here, from
// configuration, and nowhere else. Absent configuration keeps today's behaviour (ADR-0008 D4).
builder.Services.AddConfiguredSessionStore(builder.Configuration);

builder.Services.AddDiceRollerModule();
builder.Services.AddResolutionModule();
builder.Services.AddOutcomeModule();
builder.Services.AddContestModule();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();
app.MapHub<ContestHub>("/contestHub");

app.Run();

// Enable WebApplicationFactory for integration testing
public partial class Program { }
