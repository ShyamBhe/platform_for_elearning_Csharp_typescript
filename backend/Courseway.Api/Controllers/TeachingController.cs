using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

/// <summary>What a teacher does for an offering: see the roster, schedule classes, take attendance.</summary>
[Route("api")]
public class TeachingController(AppDbContext db) : ApiBase(db)
{
    /// <summary>The offerings I teach (admins see all of them).</summary>
    [HttpGet("teaching")]
    public async Task<IActionResult> Teaching()
    {
        var actor = await RequireStaffAsync();
        IQueryable<CoursePerCycle> query = Db.CoursesPerCycle;
        if (!actor.IsAdmin)
        {
            var tid = actor.Teacher!.TeacherId;
            query = query.Where(o => o.Teachers.Any(t => t.TeacherId == tid));
        }
        return Ok(await BuildOfferingsAsync(query, null));
    }

    /// <summary>Everyone enrolled in the offering, with lesson, attendance and quiz progress.</summary>
    [HttpGet("offerings/{courseId}/{cycleId}/roster")]
    public async Task<IActionResult> Roster(string courseId, string cycleId)
    {
        var actor = await RequireStaffAsync();
        await EnsureCanManageOfferingAsync(actor, courseId, cycleId);
        await GetOfferingOr404Async(courseId, cycleId);

        var today = Today;
        var held = await Db.Classes.CountAsync(c => c.CourseId == courseId && c.CycleId == cycleId && c.ClassDate <= today);
        var totalLessons = await Db.Lessons.CountAsync(l => l.Module.CourseId == courseId);

        var students = await Db.Enrollments.Where(e => e.CourseId == courseId && e.CycleId == cycleId)
            .OrderBy(e => e.Student.StudentName)
            .Select(e => new { e.StudentId, e.Student.StudentName, e.Student.Email, e.EnrollmentDate, e.Cancelled, e.CancellationReason })
            .ToListAsync();

        var rows = new List<RosterRow>();
        foreach (var s in students)
        {
            var sid = s.StudentId;
            var done = await Db.LessonProgressRows.CountAsync(p => p.StudentId == sid && p.Lesson.Module.CourseId == courseId);
            var attended = await Db.AttendanceRecords.CountAsync(a => a.StudentId == sid && a.CourseId == courseId && a.CycleId == cycleId);
            var best = await Db.QuizAttempts.Where(a => a.StudentId == sid && a.Quiz.CourseId == courseId).MaxAsync(a => (int?)a.Percent);
            rows.Add(new RosterRow(s.StudentId, s.StudentName, s.Email, s.EnrollmentDate, s.Cancelled, s.CancellationReason,
                Percent(done, totalLessons), attended, held, best));
        }
        return Ok(rows);
    }

    // ===================== classes =====================
    [HttpGet("offerings/{courseId}/{cycleId}/classes")]
    public async Task<IActionResult> Classes(string courseId, string cycleId)
    {
        var actor = await RequireActorAsync();
        var allowed = await CanManageOfferingAsync(actor, courseId, cycleId)
                      || (actor.Student is not null && await IsActivelyEnrolledInOfferingAsync(actor.Student.StudentId, courseId, cycleId));
        if (!allowed) throw new ApiException(403, "You cannot see the classes of this course");

        var classes = await Db.Classes.Include(c => c.Teacher)
            .Where(c => c.CourseId == courseId && c.CycleId == cycleId)
            .OrderBy(c => c.ClassDate).ThenBy(c => c.StartTime)
            .ToListAsync();
        return Ok(classes.Select(c => c.ToDto()).ToList());
    }

    private async Task<string> ResolveTeacherAsync(Actor actor, string courseId, string cycleId, string? requested)
    {
        var teacherId = requested ?? actor.Teacher?.TeacherId
                        ?? throw new ApiException(422, "Choose the teacher who gives this class");
        var assigned = await Db.TeachersPerCourse.AnyAsync(t => t.CourseId == courseId && t.CycleId == cycleId && t.TeacherId == teacherId);
        if (!assigned) throw new ApiException(422, "That teacher is not assigned to this course in this cycle");
        return teacherId;
    }

    private static void ValidateClass(CoursePerCycle offering, ClassRequest req)
    {
        if (req.EndTime <= req.StartTime) throw new ApiException(422, "The class must end after it starts");
        if (req.ClassDate < offering.CourseStartDate || req.ClassDate > offering.CourseEndDate)
            throw new ApiException(422, $"The class date must fall inside the course dates ({offering.CourseStartDate:yyyy-MM-dd} to {offering.CourseEndDate:yyyy-MM-dd})");
    }

    [HttpPost("offerings/{courseId}/{cycleId}/classes")]
    public async Task<IActionResult> CreateClass(string courseId, string cycleId, ClassRequest req)
    {
        var actor = await RequireStaffAsync();
        await EnsureCanManageOfferingAsync(actor, courseId, cycleId);
        var offering = await GetOfferingOr404Async(courseId, cycleId);
        ValidateClass(offering, req);
        var teacherId = await ResolveTeacherAsync(actor, courseId, cycleId, req.TeacherId);

        var next = (await Db.Classes.Where(c => c.CourseId == courseId && c.CycleId == cycleId)
                       .MaxAsync(c => (int?)c.ClassNo) ?? 0) + 1;
        var session = new ClassSession
        {
            CourseId = courseId, CycleId = cycleId, ClassNo = next, TeacherId = teacherId,
            ClassTitle = req.ClassTitle.Trim(), ClassDate = req.ClassDate!.Value,
            StartTime = req.StartTime!.Value, EndTime = req.EndTime!.Value,
        };
        Db.Classes.Add(session);
        await Db.SaveChangesAsync();
        await Db.Entry(session).Reference(c => c.Teacher).LoadAsync();
        return StatusCode(201, session.ToDto());
    }

    [HttpPut("offerings/{courseId}/{cycleId}/classes/{classNo:int}")]
    public async Task<IActionResult> UpdateClass(string courseId, string cycleId, int classNo, ClassRequest req)
    {
        var actor = await RequireStaffAsync();
        await EnsureCanManageOfferingAsync(actor, courseId, cycleId);
        var offering = await GetOfferingOr404Async(courseId, cycleId);
        var session = await Db.Classes.FindAsync(courseId, cycleId, classNo) ?? throw new ApiException(404, "Class not found");
        ValidateClass(offering, req);

        session.TeacherId = await ResolveTeacherAsync(actor, courseId, cycleId, req.TeacherId ?? session.TeacherId);
        session.ClassTitle = req.ClassTitle.Trim();
        session.ClassDate = req.ClassDate!.Value;
        session.StartTime = req.StartTime!.Value;
        session.EndTime = req.EndTime!.Value;
        await Db.SaveChangesAsync();
        await Db.Entry(session).Reference(c => c.Teacher).LoadAsync();
        return Ok(session.ToDto());
    }

    [HttpDelete("offerings/{courseId}/{cycleId}/classes/{classNo:int}")]
    public async Task<IActionResult> DeleteClass(string courseId, string cycleId, int classNo)
    {
        var actor = await RequireStaffAsync();
        await EnsureCanManageOfferingAsync(actor, courseId, cycleId);
        var session = await Db.Classes.FindAsync(courseId, cycleId, classNo) ?? throw new ApiException(404, "Class not found");
        Db.Classes.Remove(session); // its attendance rows are removed with it
        await Db.SaveChangesAsync();
        return NoContent();
    }

    // ===================== attendance =====================
    private async Task<List<AttendanceRow>> BuildAttendanceAsync(string courseId, string cycleId, int classNo)
    {
        var enrolled = await Db.Enrollments
            .Where(e => e.CourseId == courseId && e.CycleId == cycleId && !e.Cancelled)
            .OrderBy(e => e.Student.StudentName)
            .Select(e => new { e.StudentId, e.Student.StudentName })
            .ToListAsync();
        var records = await Db.AttendanceRecords
            .Where(a => a.CourseId == courseId && a.CycleId == cycleId && a.ClassNo == classNo)
            .ToListAsync();
        var byStudent = records.ToDictionary(r => r.StudentId);

        return enrolled.Select(s => byStudent.TryGetValue(s.StudentId, out var r)
            ? new AttendanceRow(s.StudentId, s.StudentName, true, r.TimeArrive, r.TimeLeave)
            : new AttendanceRow(s.StudentId, s.StudentName, false, null, null)).ToList();
    }

    [HttpGet("offerings/{courseId}/{cycleId}/classes/{classNo:int}/attendance")]
    public async Task<IActionResult> GetAttendance(string courseId, string cycleId, int classNo)
    {
        var actor = await RequireStaffAsync();
        await EnsureCanManageOfferingAsync(actor, courseId, cycleId);
        if (!await Db.Classes.AnyAsync(c => c.CourseId == courseId && c.CycleId == cycleId && c.ClassNo == classNo))
            throw new ApiException(404, "Class not found");
        return Ok(await BuildAttendanceAsync(courseId, cycleId, classNo));
    }

    /// <summary>Saves who was present. A student without a row is absent.</summary>
    [HttpPut("offerings/{courseId}/{cycleId}/classes/{classNo:int}/attendance")]
    public async Task<IActionResult> SaveAttendance(string courseId, string cycleId, int classNo, AttendanceUpdateRequest req)
    {
        var actor = await RequireStaffAsync();
        await EnsureCanManageOfferingAsync(actor, courseId, cycleId);
        if (!await Db.Classes.AnyAsync(c => c.CourseId == courseId && c.CycleId == cycleId && c.ClassNo == classNo))
            throw new ApiException(404, "Class not found");

        var enrolledIds = (await Db.Enrollments
            .Where(e => e.CourseId == courseId && e.CycleId == cycleId && !e.Cancelled)
            .Select(e => e.StudentId).ToListAsync()).ToHashSet();

        var present = req.Entries.Where(x => x.Present).GroupBy(x => x.StudentId).Select(g => g.First()).ToList();
        var unknown = present.Where(x => !enrolledIds.Contains(x.StudentId)).Select(x => x.StudentId).ToList();
        if (unknown.Count > 0) throw new ApiException(422, $"Not enrolled in this course: {string.Join(", ", unknown)}");
        if (present.Any(x => x.TimeArrive is not null && x.TimeLeave is not null && x.TimeLeave < x.TimeArrive))
            throw new ApiException(422, "Leaving time cannot be before arrival time");

        var existing = await Db.AttendanceRecords
            .Where(a => a.CourseId == courseId && a.CycleId == cycleId && a.ClassNo == classNo)
            .ToListAsync();
        var keep = present.Select(x => x.StudentId).ToHashSet();
        Db.AttendanceRecords.RemoveRange(existing.Where(r => !keep.Contains(r.StudentId)));

        foreach (var entry in present)
        {
            var row = existing.FirstOrDefault(r => r.StudentId == entry.StudentId);
            if (row is null)
            {
                Db.AttendanceRecords.Add(new Attendance
                {
                    CourseId = courseId, CycleId = cycleId, ClassNo = classNo, StudentId = entry.StudentId,
                    TimeArrive = entry.TimeArrive, TimeLeave = entry.TimeLeave,
                });
            }
            else
            {
                row.TimeArrive = entry.TimeArrive;
                row.TimeLeave = entry.TimeLeave;
            }
        }
        await Db.SaveChangesAsync();
        return Ok(await BuildAttendanceAsync(courseId, cycleId, classNo));
    }
}
