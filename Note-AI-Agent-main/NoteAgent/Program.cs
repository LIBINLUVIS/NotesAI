using Google.Apis.Auth.OAuth2;
using Google.Apis.Docs.v1;
using Google.Apis.Drive.v3;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using NoteAgent.Data;
using NoteAgent.Infrastructure;
using NoteAgent.Services;
using NoteAgent.Services.Interfaces;
using NSwag.AspNetCore;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

#region SemanticKernal Config

var deploymentName = builder.Configuration["Azure:OpenAI:DeploymentName"];
var apiKey = builder.Configuration["Azure:OpenAI:ApiKey"];
var endpoint = builder.Configuration["Azure:OpenAI:Endpoint"];

// Configure both Azure OpenAI and Ollama
builder.Services.AddKernel()
    .AddAzureOpenAIChatCompletion(deploymentName, endpoint, apiKey)
    .AddOllamaChatCompletion(modelId: "llama2", endpoint: new Uri("http://localhost:11434"));

builder.Services.AddSingleton<ChatHistoryAgentThread>();

#region
builder.Services.AddDbContext<NoteAIDataContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
#endregion
#endregion

builder.Services.AddScoped<IChatAgent, ChatAgent>();
builder.Services.AddScoped<IImageAnalysisAgent, ImageAnalysisAgent>();
builder.Services.AddScoped<IOcrService, OcrService>();
builder.Services.AddScoped<INoteService, NoteService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<OllamaClient>();
builder.Services.AddHttpClient();
#region GoogleAPI Credentials
builder.Services.AddSingleton<GoogleCredential>(creds =>
{
    var credential = GoogleCredential.FromFile("/Users/libinluvis/Developer/Notes-AI/Note-AI-Agent-main/NoteAgent/Env/creds.json")
            .CreateScoped(DocsService.Scope.Documents, DriveService.Scope.Drive);
    return credential;
});
#endregion

#region Jwt Authentication

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(jwtBearerOptions =>
    {
        jwtBearerOptions.RequireHttpsMetadata = false;
        jwtBearerOptions.SaveToken = true;
        jwtBearerOptions.TokenValidationParameters = AuthServerTokenConfiguration.GetTokenValidationParams(builder.Configuration);
        
    });

#endregion
builder.Services.AddCors(config =>
{
    config.AddPolicy("AllowAll", policy =>
    {
        policy.WithOrigins("http://localhost:4200") 
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});
builder.Services.AddAuthorization();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSwaggerGen(c =>
{
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    c.IncludeXmlComments(xmlPath);
});
builder.Services.AddControllers();
SwaggerConfig.AddSwagger(builder.Services);
var app = builder.Build();

// Configure the HTTP request pipeline.

// app.UseSwagger();
// app.UseSwaggerUI();
app.UseOpenApi();
app.UseSwaggerUi(settings =>
{
    settings.OAuth2Client = new OAuth2ClientSettings
    {
       ClientId = "",
       AppName = "NotesAI-APIs"
    };
});

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
/*app.UseMiddleware<UserDetailMiddleware>();*/
app.UseUserDetailMiddleware();

app.MapControllers();
app.Run();
