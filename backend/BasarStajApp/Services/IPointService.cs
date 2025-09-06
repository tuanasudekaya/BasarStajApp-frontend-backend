using BasarStajApp.Entity;
using System.Collections.Generic;
using BasarStajApp.DTOs;
using System.Threading.Tasks;

namespace BasarStajApp.Services
{
    public interface IPointService
    {
        Task<Response> GetAll();
        Task<Response> GetById(int id);
        Task<Response> Add(PointCreateDto dto);
        Task<Response> Update(int id, PointUpdateDto dto);
        Task<Response> Delete(int id);
        Task<Response> AddRange(List<PointCreateDto> dtos);
    }
}
