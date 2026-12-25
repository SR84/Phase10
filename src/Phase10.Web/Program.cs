using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Phase10.Web;
using Phase10.Web.Components;
using Phase10.Web.Spiel;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton<IGameStorage, BrowserGameStorage>();
builder.Services.AddSingleton<GameService>();
builder.Services.AddSingleton<ScreenInfo>();

await builder.Build().RunAsync();
