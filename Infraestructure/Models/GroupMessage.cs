using System;
using System.Collections.Generic;

namespace Infraestructure.Models;

public partial class GroupMessage
{
    public Guid Id { get; set; }

    public Guid GroupId { get; set; }

    public Guid SenderId { get; set; }

    public string Content { get; set; } = null!;

    public DateTime? CreatedAt { get; set; }

    public virtual ChatGroup Group { get; set; } = null!;

    public virtual User Sender { get; set; } = null!;
}
