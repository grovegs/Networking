using System;
using GroveGames.DependencyInjection;
using GroveGames.Serialization;

namespace GroveGames.Networking.Unity
{
    public static class NetworkingContainerBuilderExtensions
    {
        public static IContainerBuilder AddHttpClient(this IContainerBuilder builder)
        {
            return builder.AddHttpClient(UnityNetworkingSettings.GetOrCreate());
        }

        public static IContainerBuilder AddHttpClient(this IContainerBuilder builder, INetworkingSettings settings)
        {
            builder.AddSingleton<IHttpTransport, UnityHttpTransport>();
            return builder.AddSingleton<IHttpClient>(resolver => new HttpClient(resolver.Resolve<IHttpTransport>(), new MessagePackSerializer(), HttpMediaType.MessagePack, settings, null));
        }

        public static IContainerBuilder AddHttpClient(this IContainerBuilder builder, INetworkingSettings settings, Func<IObjectResolver, IAccessTokenSource> accessTokenSource)
        {
            builder.AddSingleton<IHttpTransport, UnityHttpTransport>();
            return builder.AddSingleton<IHttpClient>(resolver => new HttpClient(resolver.Resolve<IHttpTransport>(), new MessagePackSerializer(), HttpMediaType.MessagePack, settings, accessTokenSource(resolver)));
        }
    }
}
