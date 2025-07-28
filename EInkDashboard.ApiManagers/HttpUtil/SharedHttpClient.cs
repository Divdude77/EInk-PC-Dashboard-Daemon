using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EInkDashboard.ApiManagers.HttpUtil
{
    internal static class SharedHttpClient
    {
        private static readonly HttpClient _client = new();

        public static HttpClient GetClient()
        {
            return _client;
        }
    }
}
