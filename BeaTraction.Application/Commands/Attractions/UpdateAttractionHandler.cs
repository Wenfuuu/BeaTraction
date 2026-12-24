using BeaTraction.Application.DTOs.Attractions.Response;
using BeaTraction.Application.Interfaces;
using BeaTraction.Domain.Events.Attractions;
using BeaTraction.Domain.Interfaces;
using MediatR;

namespace BeaTraction.Application.Commands.Attractions;

public class UpdateAttractionHandler : IRequestHandler<UpdateAttractionCommand, AttractionDto>
{
    private readonly IAttractionRepository _attractionRepository;
    private readonly IScheduleAttractionRepository _scheduleAttractionRepository;
    private readonly IFileStorage _fileStorage;
    private readonly IPublisher _publisher;

    public UpdateAttractionHandler(
        IAttractionRepository attractionRepository,
        IScheduleAttractionRepository scheduleAttractionRepository,
        IFileStorage fileStorage,
        IPublisher publisher)
    {
        _attractionRepository = attractionRepository;
        _scheduleAttractionRepository = scheduleAttractionRepository;
        _fileStorage = fileStorage;
        _publisher = publisher;
    }

    public async Task<AttractionDto> Handle(UpdateAttractionCommand request, CancellationToken cancellationToken)
    {
        var attraction = await _attractionRepository.GetByIdAsync(request.Id, cancellationToken);
        if (attraction == null)
        {
            throw new InvalidOperationException("Attraction not found");
        }

        var oldCapacity = attraction.Capacity;

        if (oldCapacity != request.Capacity)
        {
            var scheduleAttractions = await _scheduleAttractionRepository.GetAllAsync(cancellationToken);
            var affectedScheduleAttractions = scheduleAttractions
                .Where(sa => sa.AttractionId == request.Id)
                .ToList();

            var maxRegistrations = affectedScheduleAttractions.Any()
            ? affectedScheduleAttractions.Max(sa => sa.Registrations?.Count ?? 0)
            : 0;

            if (request.Capacity < maxRegistrations)
            {
                throw new InvalidOperationException(
                    $"Cannot reduce capacity to {request.Capacity}. " +
                    $"There are already {maxRegistrations} registrations for this attraction. " +
                    $"Capacity must be at least {maxRegistrations}.");
            }
        }

        string? replacedImageKey = null;
        if (request.Image != null && request.Image.Length > 0)
        {
            await using var stream = request.Image.OpenReadStream();
            replacedImageKey = attraction.ImageKey;
            attraction.ImageKey = await _fileStorage.UploadFileAsync(stream, request.Image.FileName, request.Image.ContentType);
        }

        attraction.Name = request.Name;
        attraction.Description = request.Description;
        attraction.Capacity = request.Capacity;

        await _attractionRepository.UpdateAsync(attraction, cancellationToken);

        if (!string.IsNullOrEmpty(replacedImageKey))
        {
            await _fileStorage.DeleteFileAsync(replacedImageKey);
        }

        var domainEvent = new AttractionUpdatedEvent(
            attraction.Id,
            attraction.Name,
            attraction.Capacity
        );
        await _publisher.Publish(domainEvent, cancellationToken);

        return new AttractionDto
        {
            Id = attraction.Id,
            Name = attraction.Name,
            Description = attraction.Description,
            ImageUrl = _fileStorage.GetFileUrl(attraction.ImageKey),
            Capacity = attraction.Capacity,
            CreatedAt = attraction.CreatedAt
        };
    }
}
