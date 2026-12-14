using System.Threading;
using System.Threading.Tasks;
using GroveGames.DependencyInjection;
using NUnit.Framework;

namespace GroveGames.Networking.Unity.DependencyInjection.Editor.Tests
{
    public sealed class NetworkingContainerBuilderExtensionsTests
    {
        [Test]
        public void AddHttpClient_Default_RegistersTheUnityClient()
        {
            var builder = new ContainerBuilder();

            builder.AddHttpClient();
            var container = builder.Build();

            Assert.IsInstanceOf<UnityHttpClient>(container.Resolve<IHttpClient>());
            Assert.AreSame(container.Resolve<IHttpClient>(), container.Resolve<IHttpClient>());
        }

        [Test]
        public void AddHttpClient_Settings_RegistersClient()
        {
            var builder = new ContainerBuilder();

            builder.AddHttpClient(new NetworkingSettings("https://example.test", 5f, 2, 0f));
            var container = builder.Build();

            Assert.IsInstanceOf<UnityHttpClient>(container.Resolve<IHttpClient>());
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

            Assert.IsInstanceOf<UnityHttpClient>(container.Resolve<IHttpClient>());
            Assert.AreEqual(1, resolved);
        }

        private sealed class FakeAccessTokenSource : IAccessTokenSource
        {
            public ValueTask<AccessTokenResult> GetTokenAsync(CancellationToken cancellationToken)
            {
                return new ValueTask<AccessTokenResult>(new AccessTokenResult("token", HttpError.None));
            }

            public ValueTask<AccessTokenResult> ReplaceTokenAsync(string refusedToken, CancellationToken cancellationToken)
            {
                return new ValueTask<AccessTokenResult>(new AccessTokenResult(null, HttpError.Refused));
            }
        }
    }
}
