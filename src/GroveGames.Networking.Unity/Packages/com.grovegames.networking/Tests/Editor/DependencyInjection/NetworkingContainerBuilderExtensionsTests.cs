using System.Threading;
using System.Threading.Tasks;
using GroveGames.DependencyInjection;
using NUnit.Framework;

namespace GroveGames.Networking.Unity.DependencyInjection.Editor.Tests
{
    public sealed class NetworkingContainerBuilderExtensionsTests
    {
        [Test]
        public void AddHttpClient_Default_RegistersClientOverTheUnityTransport()
        {
            var builder = new ContainerBuilder();

            builder.AddHttpClient();
            var container = builder.Build();

            Assert.IsInstanceOf<HttpClient>(container.Resolve<IHttpClient>());
            Assert.IsInstanceOf<UnityHttpTransport>(container.Resolve<IHttpTransport>());
            Assert.AreSame(container.Resolve<IHttpClient>(), container.Resolve<IHttpClient>());
        }

        [Test]
        public void AddHttpClient_Settings_RegistersClient()
        {
            var builder = new ContainerBuilder();

            builder.AddHttpClient(new NetworkingSettings("https://example.test", 5f, 2, 0f));
            var container = builder.Build();

            Assert.IsInstanceOf<HttpClient>(container.Resolve<IHttpClient>());
        }

        [Test]
        public void AddHttpClient_AccessTokenSource_ResolvesItFromTheContainer()
        {
            var builder = new ContainerBuilder();
            var source = new FakeAccessTokenSource();
            builder.AddSingleton<IAccessTokenSource>(source);
            var resolved = 0;

            builder.AddHttpClient(new NetworkingSettings("https://example.test", 5f, 2, 0f), resolver =>
            {
                resolved++;
                return resolver.Resolve<IAccessTokenSource>();
            });
            var container = builder.Build();

            Assert.IsInstanceOf<HttpClient>(container.Resolve<IHttpClient>());
            Assert.AreEqual(1, resolved);
        }

        private sealed class FakeAccessTokenSource : IAccessTokenSource
        {
            public ValueTask<string?> GetTokenAsync(CancellationToken cancellationToken)
            {
                return new ValueTask<string?>("token");
            }

            public ValueTask<bool> RenewAsync(string refusedToken, CancellationToken cancellationToken)
            {
                return new ValueTask<bool>(false);
            }
        }
    }
}
