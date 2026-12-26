using Asp.Versioning;
using FluentValidation;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Constants;
using FSH.Framework.Web.Modules;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Validation.AspNetCore;
using Scalar.AspNetCore;
using System.IdentityModel.Tokens.Jwt;
using Villsource.BuzMag.Oidc.Constants;
using Villsource.BuzMag.Oidc.Contracts.Authorization;
using Villsource.BuzMag.Oidc.Data;
using Villsource.BuzMag.Oidc.Features.v1;
using Villsource.BuzMag.Oidc.Features.v1.Applications;
using Villsource.BuzMag.Oidc.Services;

namespace Villsource.BuzMag.Oidc;

public sealed class OidcModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(OidcPermissions.All);

        builder.Services.AddHeroDbContext<OidcDbContext>();
        builder.Services.AddScoped<IDbInitializer, OidcDbInitializer>();
        builder.Services.AddValidatorsFromAssembly(typeof(OidcModule).Assembly);

        builder.Services.AddScoped<IOidcUserClaimsService, OidcUserClaimsService>();
        builder.Services.AddSingleton<IClaimsTransformation, FshClaimsTransformation>();

        builder.Services.AddOidcProvider(builder.Configuration, builder.Environment);
        
        builder.Services.AddScoped<OidcSecurityTransformer>();
        builder.Services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer<OidcSecurityTransformer>();
        });

        builder.Services.AddHealthChecks().AddDbContextCheck<OidcDbContext>(
            name: "db:oidc",
            failureStatus: HealthStatus.Unhealthy);

        builder.Services.ConfigureApplicationCookie(options =>
        {
            var redirectToLogin = options.Events.OnRedirectToLogin;
            options.Events.OnRedirectToLogin = context =>
            {
                if (!context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
                {
                    return redirectToLogin(context);
                }

                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
        });

        builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "DynamicJwtSelector";
                options.DefaultChallengeScheme = "DynamicJwtSelector";
                options.DefaultScheme = "DynamicJwtSelector";
            })
            .AddCookie(OidcConstant.CookieScheme, options =>
            {
                options.Cookie.Name = OidcConstant.CookieScheme;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromHours(24);
                options.SlidingExpiration = true;
                options.LoginPath = "/api/v1/oidc/login";
            })
            .AddPolicyScheme("DynamicJwtSelector", "Dynamic JWT Selector", options =>
            {
                options.ForwardDefaultSelector = context =>
                {
                    var authHeader = context.Request.Headers.Authorization.FirstOrDefault()?.Trim()
                        ?? context.Request.Query.FirstOrDefault(q => q.Key == "access_token").Value.ToString().Trim();

                    if (string.IsNullOrEmpty(authHeader))
                    {
                        return IdentityConstants.ApplicationScheme;
                    }
                    
                    if (authHeader.StartsWith("sk_", StringComparison.OrdinalIgnoreCase))
                    {
                        return "api_key";
                    }

                    var token = authHeader.Replace("Bearer ", string.Empty, StringComparison.Ordinal).Trim();
                    var handler = new JwtSecurityTokenHandler();

                    if (handler.CanReadToken(token))
                    {
                        try
                        {
                            if (handler.ReadJwtToken(token).Header.Alg == "RS256")
                            {
                                return OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
                            }
                        }
                        catch (Exception ex) when (ex is ArgumentException or SecurityTokenException)
                        {
                            // CanReadToken checks the shape only. Let bearer authentication reject malformed JWTs.
                            return JwtBearerDefaults.AuthenticationScheme;
                        }
                    }

                    return JwtBearerDefaults.AuthenticationScheme;
                };
            });
        
        builder.Services.Configure<ScalarOptions>(options =>
        {
            options.Authentication?.PreferredSecuritySchemes = ["OIDC"];
            options.EnablePersistentAuthentication();
        });
        
        builder.Services.Configure<AuthorizationOptions>(options =>
        {
            // ดึง Policy เดิมที่สร้างไว้ก่อนหน้านี้ออกมา
            var existingPolicy = options.GetPolicy("RequiredPermission");

            if (existingPolicy == null)
            {
                return;
            }

            // สร้าง Builder โดยโยน Policy เดิมเข้าไป (มันจะก็อปปี้ Requirements และ Schemes เดิมมาทั้งหมด)
            var policyBuilder = new AuthorizationPolicyBuilder(existingPolicy);

            // เพิ่ม Scheme ใหม่เข้าไป
            policyBuilder.AuthenticationSchemes.Clear();
            policyBuilder.AddAuthenticationSchemes("DynamicJwtSelector");

            // Build เป็น Policy ตัวใหม่
            var newPolicy = policyBuilder.Build();

            // นำไปเขียนทับ Policy ชื่อเดิมในระบบ (ASP.NET Core จะทำการ Overwrite ให้)
            options.AddPolicy("RequiredPermission", newPolicy);

            // สำคัญ: ต้องอัปเดต Default และ Fallback ด้วย 
            // เพราะโค้ดเดิมของคุณ (options.DefaultPolicy = ...) ได้ผูก reference ไว้กับ Object ของ Policy ตัวเก่าไปแล้ว
            if (options.DefaultPolicy == existingPolicy)
            {
                options.DefaultPolicy = newPolicy;
            }

            if (options.FallbackPolicy == existingPolicy)
            {
                options.FallbackPolicy = newPolicy;
            }
        });


        var assetsPath = Path.Combine(AppContext.BaseDirectory, "Oidc");
        if (!Directory.Exists(assetsPath))
        {
            Directory.CreateDirectory(assetsPath);
        }

        builder.Services.AddTransient<IStartupFilter>(sp =>
            new OidcStaticFileStartupFilter(assetsPath, "/api/v1/oidc"));
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapLoginPageEndpoints();
        endpoints.MapOidcEndpoints();

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        var group = endpoints.MapGroup("api/v{version:apiVersion}/oidc")
            .WithTags(ApiTags.Oidc)
            .WithApiVersionSet(versionSet)
            .RequireAuthorization();

        group.MapPingEndpoints();

        var appGroup = group.MapGroup("/applications")
            .WithTags("OidcApplications");

        appGroup.MapCreateApplicationEndpoint();
        appGroup.MapGetApplicationsEndpoint();
        appGroup.MapGetApplicationByIdEndpoint();
        appGroup.MapUpdateApplicationEndpoint();
        appGroup.MapDeleteApplicationEndpoint();

        endpoints.MapPost("/connect/logout", async (HttpContext httpContext) =>
            {
                await httpContext.SignOutAsync(OidcConstant.CookieScheme);
                return Results.Ok(new { Message = "Logged out from OIDC session" });
            })
            .RequireAuthorization(new Microsoft.AspNetCore.Authorization.AuthorizeAttribute
            {
                AuthenticationSchemes = OidcConstant.CookieScheme
            });
    }

    public void ConfigureMiddleware(IApplicationBuilder app)
    {
        app.Use(async (context, next) =>
        {
            if (context.User.Identity == null || !context.User.Identity.IsAuthenticated)
            {
                var result =
                    await context.AuthenticateAsync(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);

                if (result.Succeeded && result.Principal != null)
                {
                    context.User = result.Principal;
                }
            }

            await next();
        });
    }
}
