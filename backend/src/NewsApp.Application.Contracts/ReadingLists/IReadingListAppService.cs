using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace NewsApp.ReadingLists
{
    public interface IReadingListAppService : IApplicationService
    {
        Task<List<ReadingListDto>> GetListAsync();
        Task<ReadingListDto> CreateAsync(CreateUpdateReadingListDto input);
        Task<ReadingListDto> UpdateAsync(int id, CreateUpdateReadingListDto input);
        Task DeleteAsync(int id);
        Task<ReadingListDto> AddNewsAsync(int id, int newsId);
    }
}