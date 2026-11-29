namespace Library_Management_System.Models.VM.Admin
{
    public class DisplayAdminVM
    {
        public string Id { get; set; }
        public string Name { get; set; }
        [Phone]
        public string Phone { get; set; }
        [EmailAddress]
        public string Email { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
