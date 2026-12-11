using System;
using GroveGames.DependencyInjection;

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
            return builder.AddSingleton<IHttpClient>(resolver => new UnityHttpClient(settings));
        }

        public static IContainerBuilder AddHttpClient(this IContainerBuilder builder, INetworkingSettings settings, Func<IObjectResolver, IAccessTokenSource> accessTokenSource)
        {
            return builder.AddSingleton<IHttpClient>(resolver => new UnityHttpClient(settings, accessTokenSource(resolver)));
        }
    }
}
