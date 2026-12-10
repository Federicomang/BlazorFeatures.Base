using Microsoft.JSInterop;

namespace BlazorFeatures.Base.Server.Extensions
{
    public static class JSRuntimeExtensions
    {
        public static async Task<BrowserDoRequest<string>> DoRequest(this IJSRuntime jsRuntime, string url, object requestData)
        {
            try
            {
                return await jsRuntime.InvokeAsync<BrowserDoRequest<string>>("window.doRequest", url, requestData, false);
            }
            catch(Exception)
            {
                throw;
            }
        }

        public static async Task<BrowserDoRequest<T>> DoRequestAsJson<T>(this IJSRuntime jsRuntime, string url, object requestData) where T : class
        {
            try
            {
                return await jsRuntime.InvokeAsync<BrowserDoRequest<T>>("window.doRequest", url, requestData, true);
            }
            catch(Exception)
            {
                throw;
            }
        }
    }
}
