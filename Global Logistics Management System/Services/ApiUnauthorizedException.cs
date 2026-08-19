using System;

namespace Global_Logistics_Management_System.Services
{
    public class ApiUnauthorizedException : Exception
    {
        public ApiUnauthorizedException() : base("API returned 401 Unauthorized") { }
    }
}
