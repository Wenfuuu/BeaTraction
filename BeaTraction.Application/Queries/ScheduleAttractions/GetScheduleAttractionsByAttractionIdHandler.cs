using BeaTraction.Application.DTOs.Attractions.Response;
using BeaTraction.Application.DTOs.ScheduleAttractions.Response;
using BeaTraction.Application.DTOs.Schedules.Response;
using BeaTraction.Application.Interfaces;
using BeaTraction.Domain.Interfaces;
using MediatR;

namespace BeaTraction.Application.Queries.ScheduleAttractions;

public class GetScheduleAttractionsByAttractionIdHandler : IRequestHandler<GetScheduleAttractionsByAttractionIdQuery, IEnumerable<ScheduleAttractionDto>>
{
    private readonly IScheduleAttractionRepository _scheduleAttractionRepository;
    private readonly IFileStorage _fileStorage;

    public GetScheduleAttractionsByAttractionIdHandler(
        IScheduleAttractionRepository scheduleAttractionRepository,
        IFileStorage fileStorage)
    {
        _scheduleAttractionRepository = scheduleAttractionRepository;
        _fileStorage = fileStorage;
    }

    public async Task<IEnumerable<ScheduleAttractionDto>> Handle(GetScheduleAttractionsByAttractionIdQuery request, CancellationToken cancellationToken)
    {
        var scheduleAttractions = await _scheduleAttractionRepository.GetByAttractionIdAsync(request.AttractionId, cancellationToken);

        return scheduleAttractions.Select(sa => new ScheduleAttractionDto
        {
            Id = sa.Id,
            ScheduleId = sa.ScheduleId,
            AttractionId = sa.AttractionId,
            RowVersion = sa.RowVersion,
            Schedule = new ScheduleDto
            {
                Id = sa.Schedule.Id,
                Name = sa.Schedule.Name,
                StartTime = sa.Schedule.StartTime,
                EndTime = sa.Schedule.EndTime
            },
            Attraction = new AttractionDto
            {
                Id = sa.Attraction.Id,
                Name = sa.Attraction.Name,
                Description = sa.Attraction.Description,
                ImageUrl = _fileStorage.GetFileUrl(sa.Attraction.ImageKey),
                Capacity = sa.Attraction.Capacity,
                CreatedAt = sa.Attraction.CreatedAt
            }
        });
    }
}
