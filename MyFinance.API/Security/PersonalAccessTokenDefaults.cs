namespace MyFinance.API.Security
{
    public static class PersonalAccessTokenDefaults
    {
        public const string AuthenticationScheme = "PersonalAccessToken";
        public const string HeaderName = "X-Api-Key";
        public const string TokenPrefix = "mf_pat_";
        public const string ReadOnlyScope = "finance:read";
        public const string ScopeClaimType = "scope";
    }
}
