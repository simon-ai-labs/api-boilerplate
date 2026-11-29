// The namespaces the shared test infrastructure needs; linked into every project that imports
// TestInfrastructure.props.
global using System;
global using System.Collections.Concurrent;
global using System.Collections.Generic;
global using System.Linq;
global using System.Net;
global using System.Net.Http;
global using System.Net.Http.Json;
global using System.Text.Json;
global using System.Text.Json.Nodes;
global using System.Threading;
global using System.Threading.Tasks;

global using Boilerplate.Api;
global using Boilerplate.TestInfrastructure;

global using Microsoft.AspNetCore.Hosting;
global using Microsoft.AspNetCore.Mvc.Testing;
global using Microsoft.Extensions.DependencyInjection;

global using SimonAiLabs.Platform.Access;

global using Xunit;
