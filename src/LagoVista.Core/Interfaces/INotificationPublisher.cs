// --- BEGIN CODE INDEX META (do not edit) ---
using LagoVista.Core.Models;
using System;
using System.Threading.Tasks;

namespace LagoVista.Core.Interfaces
{
    public enum Channels
    {
        Org,
        Team,
        User,

        Host,
        Instance,
        DeviceRepository,
        DeviceGroup,
        Device,
        DeviceLog,
        PipelineModule,
        Route,
        DeviceConfiguration,
        MessageType,

        Dependency,

        Simulator,

        Jobs,

        DFU,

        Customer,
        ToDo,
        WorkTask,
        Inbox,

        Entity,

        EntityHealthBatch,

        WebSocketServer,

        DevOps,

        // Organization-scoped stream for persisted SoftwareComponent changes.
        SoftwareComponents,

        // Owner-scoped APTIX engineering execution and operation journal updates.
        AptixOperation,
    }

    public enum NotificationVerbosity
    {
        Diagnostics,
        Normal,
        Errors,
    }

    public enum Targets
    {
        Sms,
        WebSocket,
        Push,
        WebSocketAndPush
    }

    public interface INotificationPublisher
    {
        Task PublishAsync(Targets target, Notification notification, NotificationVerbosity verbosity = NotificationVerbosity.Normal);
        Task PublishAsync<TPayload>(Targets target, Channels channel, string channelId, TPayload message, NotificationVerbosity verbosity = NotificationVerbosity.Normal);
        Task PublishAsync<TPayload>(Targets target, Channels channel, string channelId, String text, TPayload message, NotificationVerbosity verbosity = NotificationVerbosity.Normal);
        Task PublishAsync<TEntity>(Targets target, TEntity entity, NotificationVerbosity verbosity = NotificationVerbosity.Normal) where TEntity : IIDEntity;
        Task PublishTextAsync(Targets target, Channels channel, string channelId, String text, NotificationVerbosity verbosity = NotificationVerbosity.Normal);
    }
}
