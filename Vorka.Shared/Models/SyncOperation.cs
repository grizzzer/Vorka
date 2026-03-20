namespace Vorka.Shared.Models;

/// <summary>
/// Операция синхронизации для оффлайн-режима
/// </summary>
public class SyncOperation
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string OperationType { get; set; } = string.Empty; // CREATE, UPDATE, DELETE
    public string EntityType { get; set; } = string.Empty;    // Task, TimeTrack, Comment...
    public int EntityId { get; set; }
    public string DataJson { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
    public int UserId { get; set; }
    public bool IsSynced { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
