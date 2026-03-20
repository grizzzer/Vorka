namespace Vorka.Shared.Enums;

/// <summary>
/// Режимы подключения приложения
/// </summary>
public enum ConnectionMode
{
    /// <summary>Онлайн-режим — работа через центральный сервер</summary>
    Online = 0,

    /// <summary>P2P-режим — обмен данными по Wi-Fi без сервера</summary>
    PeerToPeer = 1,

    /// <summary>Локальный режим — только свои задачи, без сети</summary>
    Local = 2
}
