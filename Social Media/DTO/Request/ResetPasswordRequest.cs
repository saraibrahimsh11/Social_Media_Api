using System.ComponentModel.DataAnnotations;

namespace Social_Media.DTOs.Request
{
    public class ResetPasswordRequest
    {
        public Guid RequestId { get; set; }
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }

        [DataType(DataType.Password),Compare(nameof(NewPassword))]
        public string ConfirmPassword { get; set; }
    }
}
