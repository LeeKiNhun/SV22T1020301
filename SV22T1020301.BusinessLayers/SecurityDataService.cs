using SV22T1020301.DataLayers.Interfaces;
using SV22T1020301.DataLayers.SQLServer;
using SV22T1020301.Models.Security;

namespace SV22T1020301.BusinessLayers
{
    public static class SecurityDataService
    {
        private static readonly IUserAccountRepository _accountDB;

        static SecurityDataService()
        {
            _accountDB = new EmployeeAccountRepository(Configuration.ConnectionString);
        }

        public static async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            string hashedPassword = CryptHelper.HashMD5(password);
            return await _accountDB.Authorize(userName, hashedPassword);
        }

        public static async Task<bool> ChangePasswordAsync(string userName, string newPassword)
        {
            string hashedPassword = CryptHelper.HashMD5(newPassword);
            return await _accountDB.ChangePassword(userName, hashedPassword);
        }
    }
}