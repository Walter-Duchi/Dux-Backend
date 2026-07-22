using System;
using System.Collections.Generic;

namespace Infraestructure.Models;

public partial class UserSession
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string ConnectionId { get; set; } = null!;

    public bool? IsConnected { get; set; }

    public DateTime? LastConnection { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
