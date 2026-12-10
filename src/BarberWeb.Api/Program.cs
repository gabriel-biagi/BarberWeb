using BarberWeb.Api.Middlewares;
using BarberWeb.Application.Common;
using BarberWeb.Application.Common.Interfaces;
using BarberWeb.Application.Services;
using BarberWeb.Application.Services.Interfaces;
using BarberWeb.Domain.Interfaces;
using BarberWeb.Infrastructure.Context;
using BarberWeb.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problemDetails = ApiProblemDetailsFactory.CreateValidation(
                context.HttpContext,
                context.ModelState);

            return new ObjectResult(problemDetails)
            {
                StatusCode = StatusCodes.Status400BadRequest,
                ContentTypes = { "application/problem+json" }
            };
        };
    })
    .AddJsonOptions(options =>
        // Aceita "20:00" além de "20:00:00" nos campos TimeOnly.
        options.JsonSerializerOptions.Converters.Add(new TimeOnlyJsonConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
    // Exemplo no formato aceito pelo TimeOnlyJsonConverter, em vez de "string".
    options.MapType<TimeOnly>(() => new OpenApiSchema
    {
        Type = "string",
        Format = "time",
        Example = new OpenApiString("14:30")
    }));

var mySqlConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options => options.UseMySql(mySqlConnectionString, ServerVersion.AutoDetect(mySqlConnectionString)));

//Repo
builder.Services.AddScoped<IOpeningHoursRepository, EfOpeningHoursRepository>();
builder.Services.AddScoped<ISchedulingHoursRepository, EfSchedulingHoursRepository>();
builder.Services.AddScoped<IProfessionalServiceOfferingRepository, EfProfessionalServiceOfferingRepository>();
builder.Services.AddScoped<IProfessionalRepository, EfProfessionalRepository>();
builder.Services.AddScoped<IServiceRepository, EfServiceRepository>();
builder.Services.AddScoped<ICustomerRepository, EfCustomerRepository>();
//Services
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IAvailableHoursService, AvailableHoursService>();
builder.Services.AddScoped<IOpeningHoursService, OpeningHoursService>();
builder.Services.AddScoped<IProfessionalServiceOfferingService, ProfessionalServiceOfferingService>();
builder.Services.AddScoped<ISchedulingHoursService, SchedulingHoursService>();
builder.Services.AddScoped<IProfessionalService, ProfessionalService>();
builder.Services.AddScoped<ICatalogServiceService, CatalogServiceService>();

builder.Services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

app.ConfigureExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
