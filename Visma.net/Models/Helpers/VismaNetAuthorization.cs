using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ONIT.VismaNetApi.Lib;

namespace ONIT.VismaNetApi.Models
{
    public class VismaNetAuthorization
    {
        public string Token { get; set; }
        public int CompanyId { get; set; }
        public bool UseProxy { get; set; }
        public int BranchId { get; set; }
        public HttpClient HttpClient { get; internal set; }
        public string VismaConnectClientId { get; set; } = null;
        public string VismaConnectClientSecret { get;set; } = null;
        public string VismaConnectTenantId { get; set; } = null;
        public string VismaConnectScopes { get; set ;} = "vismanet_erp_service_api:create vismanet_erp_service_api:delete vismanet_erp_service_api:read vismanet_erp_service_api:update";
        public string VismaConnectToken { get; set; } = null;

        public DateTimeOffset VismaConnectTokenExpire { get; set; }

        // Serializes token refreshes, so parallel requests on one client share one token request.
        private readonly SemaphoreSlim _tokenLock = new SemaphoreSlim(1, 1);

        /// <summary>
        /// The cached Visma Connect token, fetched when missing or within 5 minutes of expiry.
        /// </summary>
        internal async Task<string> GetVismaConnectTokenAsync()
        {
            if (!IsVismaConnectTokenExpired())
                return VismaConnectToken;

            await _tokenLock.WaitAsync().ConfigureAwait(false);
            try
            {
                // Another request may have refreshed it while this one waited.
                if (IsVismaConnectTokenExpired())
                {
                    var token = await VismaNetApiHelper.GetTokenFromVismaConnect(VismaConnectClientId, VismaConnectClientSecret, VismaConnectTenantId, VismaConnectScopes).ConfigureAwait(false);
                    VismaConnectTokenExpire = token.expires_on;
                    VismaConnectToken = token.access_token;
                }
                return VismaConnectToken;
            }
            finally
            {
                _tokenLock.Release();
            }
        }

        // Expire is compared against now + 5 minutes (not Expire.AddMinutes(-5)), which can't
        // overflow when Expire is still default(DateTimeOffset).
        private bool IsVismaConnectTokenExpired() =>
            VismaConnectToken == null || VismaConnectTokenExpire <= DateTimeOffset.UtcNow.AddMinutes(5);
    }
}