using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BasarStajApp.Entity;
using BasarStajApp.DTOs;
using BasarStajApp.Resources;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace BasarStajApp.Services
{
    public class AdoNetPointService : IPointService
    {
        private readonly string _connectionString;

        public AdoNetPointService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public async Task<Response> GetAll()
        {
            try
            {
                var points = new List<PointReadDto>();
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new NpgsqlCommand("SELECT \"Id\", \"Name\", \"WKT\" FROM \"Point\"", conn);
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    points.Add(new PointReadDto
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        WKT = reader.GetString(2)
                    });
                }

                return new Response { Data = points, Success = true, Message = Messages.AllPointsListed };
            }
            catch (Exception ex)
            {
                return new Response { Success = false, Message = ex.Message };
            }
        }

        public async Task<Response> GetById(int id)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new NpgsqlCommand("SELECT \"Id\", \"Name\", \"WKT\" FROM \"Point\" WHERE \"Id\" = @id", conn);
                cmd.Parameters.AddWithValue("id", id);

                await using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var dto = new PointReadDto
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        WKT = reader.GetString(2)
                    };
                    return new Response { Data = dto, Success = true, Message = Messages.PointFound };
                }

                return new Response { Success = false, Message = Messages.PointNotFound };
            }
            catch (Exception ex)
            {
                return new Response { Success = false, Message = ex.Message };
            }
        }

        public async Task<Response> Add(PointCreateDto dto)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new NpgsqlCommand(
                    "INSERT INTO \"Point\" (\"Name\", \"WKT\") VALUES (@name, @wkt) RETURNING \"Id\";", conn);
                cmd.Parameters.AddWithValue("name", dto.Name);
                cmd.Parameters.AddWithValue("wkt", dto.WKT);

                var insertedIdObj = await cmd.ExecuteScalarAsync();
                int insertedId = insertedIdObj != null ? Convert.ToInt32(insertedIdObj) : 0;

                var read = new PointReadDto { Id = insertedId, Name = dto.Name, WKT = dto.WKT };
                return new Response { Data = read, Success = true, Message = Messages.PointAddedSuccess };
            }
            catch (Exception ex)
            {
                return new Response { Success = false, Message = ex.Message };
            }
        }

        public async Task<Response> Update(int id, PointUpdateDto dto)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new NpgsqlCommand(
                    "UPDATE \"Point\" SET \"Name\" = @name, \"WKT\" = @wkt WHERE \"Id\" = @id", conn);
                cmd.Parameters.AddWithValue("id", id);
                cmd.Parameters.AddWithValue("name", dto.Name);
                cmd.Parameters.AddWithValue("wkt", dto.WKT);

                var rows = await cmd.ExecuteNonQueryAsync();
                if (rows == 0)
                    return new Response { Success = false, Message = Messages.PointNotFound };

                var read = new PointReadDto { Id = id, Name = dto.Name, WKT = dto.WKT };
                return new Response { Data = read, Success = true, Message = Messages.PointUpdatedSuccess };
            }
            catch (Exception ex)
            {
                return new Response { Success = false, Message = ex.Message };
            }
        }

        public async Task<Response> Delete(int id)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new NpgsqlCommand("DELETE FROM \"Point\" WHERE \"Id\" = @id", conn);
                cmd.Parameters.AddWithValue("id", id);

                var rows = await cmd.ExecuteNonQueryAsync();
                if (rows == 0)
                    return new Response { Success = false, Message = Messages.PointNotFound };

                return new Response { Data = true, Success = true, Message = Messages.PointDeletedSuccess };
            }
            catch (Exception ex)
            {
                return new Response { Success = false, Message = ex.Message };
            }
        }

        public async Task<Response> AddRange(List<PointCreateDto> dtos)
        {
            try
            {
                var added = new List<PointReadDto>();
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var tx = await conn.BeginTransactionAsync();
                foreach (var dto in dtos)
                {
                    await using var cmd = new NpgsqlCommand(
                        "INSERT INTO \"Point\" (\"Name\", \"WKT\") VALUES (@name, @wkt) RETURNING \"Id\";", conn, tx);
                    cmd.Parameters.AddWithValue("name", dto.Name);
                    cmd.Parameters.AddWithValue("wkt", dto.WKT);
                    var insertedIdObj = await cmd.ExecuteScalarAsync();
                    int id = insertedIdObj != null ? Convert.ToInt32(insertedIdObj) : 0;
                    added.Add(new PointReadDto { Id = id, Name = dto.Name, WKT = dto.WKT });
                }
                await tx.CommitAsync();

                return new Response { Data = added, Success = true, Message = Messages.PointAddedSuccess };
            }
            catch (Exception ex)
            {
                return new Response { Success = false, Message = ex.Message };
            }
        }
    }
}
