using System;
using System.Collections.Generic;

namespace Infraestructure.Models;

public partial class GroupMember
{
    public Guid Id { get; set; }

    public Guid GroupId { get; set; }

    public Guid UserId { get; set; }

    public DateTime? JoinedAt { get; set; }

    public virtual ChatGroup Group { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
