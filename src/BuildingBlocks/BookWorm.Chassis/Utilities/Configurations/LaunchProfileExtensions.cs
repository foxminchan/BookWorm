using BookWorm.Constants.Core;
using Microsoft.Extensions.Hosting;

namespace BookWorm.Chassis.Utilities.Configurations;

public static class LaunchProfileExtensions
{
    extension(IHostApplicationBuilder builder)
    {
        /// <summary>
        ///     Determines whether the current launch profile uses the HTTPS scheme.
        /// </summary>
        /// <returns>
        ///     <see langword="true" /> when `DOTNET_LAUNCH_PROFILE` equals <see cref="Uri.UriSchemeHttps" />; otherwise,
        ///     <see langword="false" />.
        /// </returns>
        public bool IsHttpsLaunchProfile()
        {
            return builder.Configuration["DOTNET_LAUNCH_PROFILE"] == Uri.UriSchemeHttps;
        }

        /// <summary>
        ///     Gets the URL scheme for internal service-to-service calls.
        /// </summary>
        /// <returns>
        ///     <see cref="Uri.UriSchemeHttps" /> outside Development or for HTTPS launch profiles; otherwise,
        ///     <see cref="Http.Schemes.HttpOrHttps" />.
        /// </returns>
        public string GetScheme()
        {
            if (!builder.Environment.IsDevelopment() || builder.IsHttpsLaunchProfile())
            {
                return Uri.UriSchemeHttps;
            }

            return Http.Schemes.HttpOrHttps;
        }
    }
}
