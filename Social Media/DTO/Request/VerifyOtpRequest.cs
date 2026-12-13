namespace Social_Media.DTOs.Request
{
    public class VerifyOtpRequest
    {
        public Guid RequestId { get; set; }
        public string Otp { get; set; }
    }
}
