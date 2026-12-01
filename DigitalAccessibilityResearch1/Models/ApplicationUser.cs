using AspNetCore.Identity.Mongo.Model;

namespace DigitalAccessibilityResearch1.Models;

// Identity user and role stored in MongoDB (ObjectId keys).
// User ids appear in other collections as the ObjectId's 24-character hex string.
public class ApplicationUser : MongoUser
{
}

public class ApplicationRole : MongoRole
{
    public ApplicationRole() { }
    public ApplicationRole(string name) : base(name) { }
}
