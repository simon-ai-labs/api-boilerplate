// Every namespace this project needs, and nothing else. No other file carries a using directive
// (AGENTS.md section 11, enforced by UsingDirectiveRules).
global using System;
global using System.Collections.Generic;
global using System.ComponentModel;
global using System.ComponentModel.DataAnnotations;
global using System.Diagnostics;
global using System.Globalization;
global using System.Linq;
global using System.Text.Json;
global using System.Text.Json.Serialization;
global using System.Threading;
global using System.Threading.Tasks;

global using Boilerplate.Api.Configuration;
global using Boilerplate.Api.Controllers;
global using Boilerplate.Api.Domain;
global using Boilerplate.Api.Domain.Exceptions;
global using Boilerplate.Api.Dtos;
global using Boilerplate.Api.Interfaces;
global using Boilerplate.Api.Middleware;
global using Boilerplate.Api.Services;

global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Diagnostics.HealthChecks;
global using Microsoft.AspNetCore.Hosting;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.OpenApi;
global using Microsoft.AspNetCore.Routing;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Options;
global using Microsoft.OpenApi;

global using ModelContextProtocol.Protocol;
global using ModelContextProtocol.Server;

global using Scalar.AspNetCore;

global using SimonAiLabs.Platform.Access;
