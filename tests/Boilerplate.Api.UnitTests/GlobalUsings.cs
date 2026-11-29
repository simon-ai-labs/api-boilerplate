// Every namespace this test project needs (AGENTS.md section 11).
global using System;
global using System.Collections.Generic;
global using System.Globalization;
global using System.IO;
global using System.Text.Json;
global using System.Threading;
global using System.Threading.Tasks;

global using Boilerplate.Api.Controllers;
global using Boilerplate.Api.Domain;
global using Boilerplate.Api.Domain.Exceptions;
global using Boilerplate.Api.Dtos;
global using Boilerplate.Api.Interfaces;
global using Boilerplate.Api.Middleware;
global using Boilerplate.Api.Services;

global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Http.Features;
global using Microsoft.AspNetCore.Routing;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Logging.Abstractions;

global using NSubstitute;

global using SimonAiLabs.Platform.Access;

global using Xunit;
