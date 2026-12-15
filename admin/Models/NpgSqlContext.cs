using System;
using System.Data;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

using Npgsql;
using NpgsqlTypes;

namespace Epa.Camd.Quartz.Scheduler.Models
{
    public class NpgSqlContext : DbContext
    {
        private readonly ILogger _logger;
        public IConfiguration Configuration { get; }

        public DbSet<BulkFileMetadata> BulkFileMetadataSet { get; set; }
        public DbSet<BulkFileQueue> BulkFileQueue { get; set; }
        public DbSet<JobConfiguration> JobConfigurations { get; set; }
        public DbSet<JobLog> JobLogs { get; set; }
        public DbSet<ReportingPeriod> ReportingPeriods { get; set; }
        public DbSet<BulkFileLog> BulkFileLogs { get; set; }
        public DbSet<InventoryStatusLog> InventoryStatusLogs { get; set; }

        public DbSet<SubmissionSet> SubmissionSet { get; set; }
        public DbSet<Submission> Submissions { get; set; }

        public DbSet<ImportSet> ImportSet { get; set; }
        public DbSet<ImportQueue> ImportQueue { get; set; }

        public DbSet<EmailToProcess> EmailToProcessQueue { get; set; }
        public DbSet<EmailToSend> EmailToSend { get; set; }
        public DbSet<ProgramCode> ProgramCodes { get; set; }
        //public DbSet<EmissionEvaluation> EmissionEvaluations { get; set; } 
        public DbSet<EvaluationSet> EvaluationSet { get; set; }
        public DbSet<Evaluation> Evaluations { get; set; }
        public DbSet<SeverityCode> SeverityCodes { get; set; }
        public DbSet<EmissionEvaluation> EmissionEvaluations { get; set; }
        public DbSet<EvalStatusCode> EvalStatusCodes { get; set; }
        public DbSet<CheckSession> CheckSessions { get; set; }
        public DbSet<CorsOptions> CorsOptions { get; set; }
        public DbSet<Facility> Facilities { get; set; }
        public DbSet<MonitorPlan> MonitorPlans { get; set; }

        public DbSet<CertEvent> CertEvents { get; set; }

        public DbSet<TestSummary> TestSummaries { get; set; }

        public DbSet<TestExtensionExemption> TestExtensionExemptions { get; set; }
        public DbSet<MonitorLocation> MonitorLocations { get; set; }
        public DbSet<MonitorPlanLocation> MonitorPlanLocations { get; set; }

        public DbSet<PdemReport> PdemReport { get; set; }

        public DbSet<ClientConfig> ClientConfigurations { get; set; }

        public NpgSqlContext(IConfiguration configuration, ILogger<NpgSqlContext> logger, DbContextOptions<NpgSqlContext> options) : base(options)
        {
            _logger = logger;
            Configuration = configuration;
        }
        public async Task CreateBulkFileRecord(string name, Guid parent_id, int? year, int? quarter, string stateCd, string dataType, string subType, string url, string fileName, Guid job_id, string program_code)
        {
            try
            {
                Guid child_job_id = Guid.NewGuid();
                BulkFileQueue jl = new BulkFileQueue();
                jl.JobId = child_job_id;
                jl.ParentJobId = parent_id;
                jl.AddDate = Utils.getCurrentEasternTime();
                jl.StartDate = null;
                jl.EndDate = null;
                jl.StatusCd = "QUEUED";
                jl.Year = year;
                jl.Quarter = quarter;
                jl.StateCode = stateCd;
                jl.DataType = dataType;
                jl.SubType = subType;
                jl.Url = url;
                jl.FileName = fileName;
                jl.ProgramCode = program_code;
                jl.JobName = name;
                await this.BulkFileQueue.AddAsync(jl);
                await this.SaveChangesAsync();
            }
            catch (Exception e)
            {
                throw new Exception(e.Message);
            }
        }

        public async Task<List<ProgramCode>> getProgramCodes()
        {
            return await this.ProgramCodes.ToListAsync();
        }

        public async Task<List<List<Object>>> ExecuteSqlQuery(string commandText, int columns)
        {

            var connectionString = this.Database.GetConnectionString();
            List<List<Object>> rows = new List<List<Object>>();

            try
            {
                using (var connection = new NpgsqlConnection(connectionString))
                {
                    if (connection.State != ConnectionState.Open)
                        connection.Open();

                    await using var cmd = new NpgsqlCommand(commandText, connection);
                    await using var reader = await cmd.ExecuteReaderAsync();

                    while (reader.Read())
                    {
                        List<Object> row = new List<Object>();

                        for (int i = 0; i < columns; i++)
                        {
                            row.Add(reader.GetProviderSpecificValue(i));
                        }

                        rows.Add(row);
                    }

                    connection.Close();
                }
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error executing query.  commandText: {commandText}", commandText);
            }

            return rows;
        }

        public void ExecuteSql(string commandText)
        {
            var connectionString = this.Database.GetConnectionString();


            _logger.LogInformation("Executing SQL command. commandText: {commandText}", commandText);
            try
            {
                using (var connection = new NpgsqlConnection(connectionString))
                {
                    if (connection.State != ConnectionState.Open)
                        connection.Open();

                    using (var cmd = new NpgsqlCommand(commandText, connection))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    connection.Close();
                }
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error executing sql command.  commandText: {commandText}", commandText);
            }
        }

        public void ExecuteSql(string tableName, string commandText, DataSet ds)
        {
            var connectionString = this.Database.GetConnectionString();

            using (var connection = new NpgsqlConnection(connectionString))
            {
                if (connection.State != ConnectionState.Open)
                    connection.Open();

                var command = connection.CreateCommand();
                command.CommandText = commandText;

                DataTable dt = new DataTable(tableName);
                NpgsqlDataAdapter da = new NpgsqlDataAdapter(command);
                da.Fill(dt);
                ds.Tables.Add(dt);

                connection.Close();
            }
        }

        public NpgsqlCommand ExecuteProcedure(string name, List<NpgsqlParameter> parameters)
        {
            var connectionString = this.Database.GetConnectionString();
            var connection = new NpgsqlConnection(connectionString);

            var command = ExecuteProcedure(name, parameters, connection);

            connection.Close();

            return command;
        }

        /// <summary>
        /// Creates and executes a stored procedure command, setting the passed command and connection timeouts if they are passed.
        /// </summary>
        /// <param name="name">The name of the stored procedure to execute.</param>
        /// <param name="parameters">The list of NpgSql parameters for the stored procedure.</param>
        /// <param name="connectionTimeout">When not null, the connection timeout to use.</param>
        /// <param name="commandTimeout">When not null, the command timeout to use.</param>
        /// <param name="statementTimeout">When not null, the command timeout to use.</param>
        /// <returns>The created command object</returns>
        public NpgsqlCommand ExecuteProcedure(string name, List<NpgsqlParameter> parameters, int? connectionTimeout = null, int? commandTimeout = null, int? statementTimeout = null)
        {
            var connectionString = this.Database.GetConnectionString();
            {
                var builder = new NpgsqlConnectionStringBuilder(connectionString);

                if (commandTimeout.HasValue) builder.CommandTimeout = commandTimeout.Value;
                if (connectionTimeout.HasValue) builder.Timeout = connectionTimeout.Value;

                if (statementTimeout.HasValue)
                {
                    // Add the statement timeout to the Options parameter
                    string options = builder.Options;
                    if (!string.IsNullOrEmpty(options))
                    {
                        options += " ";
                    }
                    options += $"-c statement_timeout={statementTimeout.Value}";
                    builder.Options = options;
                }

                connectionString = builder.ConnectionString;
            }

            using var connection = new NpgsqlConnection(connectionString);

            var command = ExecuteProcedure(name, parameters, connection);

            connection.Close();

            return command;
        }

        public NpgsqlCommand ExecuteProcedure(string name, List<NpgsqlParameter> parameters, NpgsqlConnection connection, NpgsqlTransaction transaction = null)
        {
            if (connection.State != ConnectionState.Open)
                connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = name;
            command.CommandType = CommandType.StoredProcedure;
            if (transaction != null)
            {
                command.Transaction = transaction;
            }

            foreach (var param in parameters)
            {
                command.Parameters.Add(param);
            }

            command.ExecuteNonQuery();

            return command;
        }

        public NpgsqlParameter CreateParameter(string name, string value, NpgsqlDbType type, ParameterDirection direction)
        {
            object oValue = value;
            if (string.IsNullOrEmpty(value))
            {
                oValue = System.DBNull.Value;
            }

            NpgsqlParameter param = new NpgsqlParameter();
            param.Value = oValue;
            param.ParameterName = name;
            param.NpgsqlDbType = type;
            param.Direction = direction;
            return param;
        }
    }
}
