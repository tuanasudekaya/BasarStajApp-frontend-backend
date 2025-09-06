using BasarStajApp.Entity;
using BasarStajApp.DTOs;
using BasarStajApp.Repositories.Interfaces;
using NetTopologySuite;
using NetTopologySuite.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BasarStajApp.Services
{
    public class EfPointService : IPointService
    {
        private readonly IUnitOfWork _unitOfWork;

        public EfPointService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Response> GetAll()
        {
            var points = await _unitOfWork.Repository<Point>().GetAllAsync();

            var readDtos = points.Select(p => new PointReadDto
            {
                Id = p.Id,
                Name = p.Name,
                WKT = p.WKT,
                Type = p.Type   // Yeni alan eklendi
            }).ToList();

            return new Response
            {
                Success = true,
                Message = "Tüm noktalar listelendi.",
                Data = readDtos
            };
        }

        public async Task<Response> GetById(int id)
        {
            var point = await _unitOfWork.Repository<Point>().GetByIdAsync(id);

            if (point == null)
                return new Response { Success = false, Message = "Kayıt bulunamadı." };

            var readDto = new PointReadDto
            {
                Id = point.Id,
                Name = point.Name,
                WKT = point.WKT,
                Type = point.Type   // Yeni alan eklendi
            };

            return new Response
            {
                Success = true,
                Message = "Kayıt bulundu.",
                Data = readDto
            };
        }

        public async Task<Response> Add(PointCreateDto dto)
        {
            var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
            var wktReader = new WKTReader(geometryFactory);

            var point = new Point
            {
                Name = dto.Name,
                WKT = dto.WKT,
                Type = dto.Type,  // Yeni alan ekleniyor
                Geom = wktReader.Read(dto.WKT)
            };

            await _unitOfWork.Repository<Point>().AddAsync(point);
            await _unitOfWork.CompleteAsync();

            var readDto = new PointReadDto
            {
                Id = point.Id,
                Name = point.Name,
                WKT = point.WKT,
                Type = point.Type
            };

            return new Response
            {
                Success = true,
                Message = "Kayıt başarıyla eklendi.",
                Data = readDto
            };
        }

        public async Task<Response> Update(int id, PointUpdateDto dto)
        {
            var point = await _unitOfWork.Repository<Point>().GetByIdAsync(id);
            if (point == null)
                return new Response { Success = false, Message = "Güncellenecek kayıt bulunamadı." };

            var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
            var wktReader = new WKTReader(geometryFactory);

            point.Name = dto.Name;
            point.WKT = dto.WKT;
            point.Type = dto.Type;  // Güncelleme sırasında Type
            point.Geom = wktReader.Read(dto.WKT);

            _unitOfWork.Repository<Point>().Update(point);
            await _unitOfWork.CompleteAsync();

            var readDto = new PointReadDto
            {
                Id = point.Id,
                Name = point.Name,
                WKT = point.WKT,
                Type = point.Type
            };

            return new Response
            {
                Success = true,
                Message = "Kayıt başarıyla güncellendi.",
                Data = readDto
            };
        }

        public async Task<Response> Delete(int id)
        {
            var point = await _unitOfWork.Repository<Point>().GetByIdAsync(id);
            if (point == null)
                return new Response { Success = false, Message = "Silinecek kayıt bulunamadı." };

            _unitOfWork.Repository<Point>().Delete(point);
            await _unitOfWork.CompleteAsync();

            return new Response
            {
                Success = true,
                Message = "Kayıt başarıyla silindi."
            };
        }

        public async Task<Response> AddRange(List<PointCreateDto> dtos)
        {
            var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
            var wktReader = new WKTReader(geometryFactory);

            var points = dtos.Select(dto => new Point
            {
                Name = dto.Name,
                WKT = dto.WKT,
                Type = dto.Type,  // Yeni alan ekleniyor
                Geom = wktReader.Read(dto.WKT)
            }).ToList();

            foreach (var point in points)
                await _unitOfWork.Repository<Point>().AddAsync(point);

            await _unitOfWork.CompleteAsync();

            var readDtos = points.Select(p => new PointReadDto
            {
                Id = p.Id,
                Name = p.Name,
                WKT = p.WKT,
                Type = p.Type
            }).ToList();

            return new Response
            {
                Success = true,
                Message = $"{points.Count} kayıt başarıyla eklendi.",
                Data = readDtos
            };
        }
    }
}
