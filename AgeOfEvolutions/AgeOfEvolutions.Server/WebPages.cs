using Microsoft.Extensions.FileProviders;

namespace AgeOfEvolutions.Server;

/// <summary>Liefert die Weboberfläche aus. Ihr Quelltext liegt in <c>web/</c>, der Bau in <c>wwwroot/</c>.</summary>
public static class WebPages
{
    // Nur Eigenes laden, nichts Eingebettetes ausführen: Namen von Spielern stehen auf der Seite.
    // Stile im HTML braucht das Dialogfenster (es hält die Seite dahinter an).
    private const string CSP = "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; font-src 'self'; img-src 'self'; connect-src 'self'; "
                             + "base-uri 'none'; form-action 'self'; frame-ancestors 'none'";
    private const string MISSING = "<!doctype html><html lang=\"de\"><meta charset=\"utf-8\"><title>Age of Evolutions</title><p>Der Spielserver läuft. "
                                 + "Die Weboberfläche ist nicht gebaut: <code>npm ci && npm run build</code> in AgeOfEvolutions.Server/web, dann den Server neu bauen.</p></html>";

    public static void MapPages(this WebApplication app, string root)
    {
        app.Use((http, next) =>
        {
            http.Response.Headers.XContentTypeOptions = "nosniff";
            return next();
        });
        if (Directory.Exists(root))
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(root),
                // Dateien unter assets/ tragen eine Prüfsumme im Namen und ändern sich nie
                OnPrepareResponse = c => c.Context.Response.Headers.CacheControl =
                    c.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable"
                    : c.Context.Request.Path.StartsWithSegments("/bild") ? "public, max-age=86400" : "no-cache",
            });
        string index = Path.Combine(root, "index.html");
        IResult Page(HttpContext http)
        {
            http.Response.Headers.ContentSecurityPolicy = CSP;
            http.Response.Headers.XFrameOptions = "DENY";
            http.Response.Headers.CacheControl = "no-cache";
            return Results.Content(File.Exists(index) ? File.ReadAllText(index) : MISSING, "text/html; charset=utf-8");
        }
        app.MapGet("/", Page);
        app.MapGet("/admin", Page);
    }
}
