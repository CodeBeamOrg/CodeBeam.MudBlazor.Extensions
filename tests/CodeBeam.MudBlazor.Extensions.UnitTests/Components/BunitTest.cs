// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using MudExtensions.Docs.Services;
using MudExtensions.Services;

namespace MudExtensions.UnitTests.Components
{
    public abstract class BunitTest
    {
        protected BunitContext Context { get; private set; }

        [SetUp]
        public virtual void Setup()
        {
            Context = new();
            Context.JSInterop.Mode = JSRuntimeMode.Loose;
            Context.Services.AddMudServices(options =>
            {
                options.SnackbarConfiguration.ShowTransitionDuration = 0;
                options.SnackbarConfiguration.HideTransitionDuration = 0;
                options.PopoverOptions.CheckForPopoverProvider = false;
            });
            Context.Services.AddMudExtensions();
            Context.Services.AddScoped<MudExtensionsDocsService>();
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                Context.Dispose();
            }
            catch (Exception)
            {
                /*ignore*/
            }
        }

        /// <summary>
        /// Repeats the assertion until it holds. WaitForAssertion only checks again after a render, which JS calls from a background loop don't cause.
        /// </summary>
        protected static void Eventually(Action assertion, int timeoutMs = 3000)
        {
            var end = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (true)
            {
                try
                {
                    assertion();
                    return;
                }
                catch (Exception) when (DateTime.UtcNow < end)
                {
                    Thread.Sleep(20);
                }
            }
        }

        /// <summary>
        /// A snapshot of the JS calls, optionally of one identifier. Background scroll loops add calls while a test reads them, and bUnit's dictionary throws then, so the read is repeated.
        /// The order is only reliable within one identifier, so a skip count belongs to the identifier it was counted for.
        /// </summary>
        protected List<JSRuntimeInvocation> JsCalls(string? identifier = null, int skip = 0)
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    return Context.JSInterop.Invocations
                        .Where(x => identifier is null || x.Identifier == identifier)
                        .Skip(skip)
                        .ToList();
                }
                catch (InvalidOperationException) when (attempt < 100)
                {
                    Thread.Sleep(1);
                }
            }
        }

        protected async Task ImproveChanceOfSuccess(Func<Task> testAction)
        {
            for (int i = 0; i < 10; i++)
            {
                try
                {
                    await testAction();
                    return;
                }
                catch(Exception) { /*we don't care here*/ }
            }
            await testAction();
        }
    }
}
