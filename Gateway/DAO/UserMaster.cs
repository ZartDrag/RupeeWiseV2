using Gateway.DTO;

namespace Gateway.DAO
{
    public class UserMaster
    {
        public UserMaster() { }
        public UserMaster(UserInfo userInfo)
        {
            Id = userInfo.Id;
            Name = userInfo.Name!;
            Email = userInfo.Email!;
            Username = userInfo.Username!;
            Password = userInfo.Password!;
            Phone = userInfo.Phone;
        }


        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public string? Phone { get; set; }

        public UserInfo GetAsUserInfo()
        {
            return new UserInfo
            {
                Id = Id,
                Name = Name,
                Email = Email,
                Username = Username,
                Phone = Phone
            };
        }
    }
}