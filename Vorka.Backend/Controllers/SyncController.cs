using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vorka.Backend.Data;
using Vorka.Shared.DTOs;
using Vorka.Shared.Models;

namespace Vorka.Backend.Controllers;

/// <summary>
/// Контроллер синхронизации для оффлайн-режима:
/// push — отправить операции с устройства, pull — получить обновления с сервера
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SyncController : ControllerBase
{
    private readonly AppDbContext _db;

    public SyncController(AppDbContext db) => _db = db;

    private int UserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    /// <summary>
    /// Отправить локальные операции на сервер (batch)
    /// </summary>
    [HttpPost("push")]
    public async Task<IActionResult> Push([FromBody] SyncPushRequest request)
    {
        var conflicts = 0;

        foreach (var op in request.Operations.OrderBy(o => o.CreatedAt))
        {
            // Проверяем конфликты — есть ли более свежая операция для той же сущности
            var existing = await _db.SyncOperations
                .FirstOrDefaultAsync(s =>
                    s.EntityType == op.EntityType &&
                    s.EntityId == op.EntityId &&
                    s.CreatedAt > op.CreatedAt &&
                    s.DeviceId != request.DeviceId);

            if (existing != null)
            {
                conflicts++;
                continue; // Последнее изменение побеждает (server wins)
            }

            var syncOp = new SyncOperation
            {
                Id = op.Id,
                OperationType = op.OperationType,
                EntityType = op.EntityType,
                EntityId = op.EntityId,
                DataJson = op.DataJson,
                DeviceId = request.DeviceId,
                UserId = UserId,
                IsSynced = true,
                CreatedAt = op.CreatedAt
            };

            _db.SyncOperations.Add(syncOp);
        }

        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new
        {
            Synced = request.Operations.Count - conflicts,
            Conflicts = conflicts,
            ServerTime = DateTime.UtcNow
        }));
    }

    /// <summary>
    /// Получить обновления с сервера после указанного времени
    /// </summary>
    [HttpPost("pull")]
    public async Task<IActionResult> Pull([FromBody] SyncPushRequest request)
    {
        var operations = await _db.SyncOperations
            .Where(s =>
                s.UserId == UserId &&
                s.CreatedAt > request.LastSyncTime &&
                s.DeviceId != request.DeviceId)
            .OrderBy(s => s.CreatedAt)
            .Select(s => new SyncOperationDto
            {
                Id = s.Id,
                OperationType = s.OperationType,
                EntityType = s.EntityType,
                EntityId = s.EntityId,
                DataJson = s.DataJson,
                CreatedAt = s.CreatedAt
            })
            .ToListAsync();

        return Ok(ApiResponse<SyncPullResponse>.Ok(new SyncPullResponse
        {
            ServerTime = DateTime.UtcNow,
            Operations = operations
        }));
    }
}
