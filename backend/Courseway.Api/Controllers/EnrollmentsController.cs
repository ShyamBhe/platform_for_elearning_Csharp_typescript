using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

/// <summary>What a student does: enrol in an offering (course + cycle), cancel, and see their own learning.</summary>
[Route("api")]
public class EnrollmentsController(AppDbContext db) : ApiBase(db)
{
    [HttpPost("enrollments")]
    public async Task<IActionResult> Enroll(EnrollRequest req)
    {
        var actor = await RequireStudentAsync();
        var studentId = actor.Student!.StudentId;
        var offering = await GetOfferingOr404Async(req.CourseId, req.CycleId);
        if (offering.CourseEndDate < Today) throw new ApiException(409, "This course has already finished");

        var enrollment = await Db.Enrollments.FindAsync(req.CourseId, req.CycleId, studentId);
        if (enrollment is null)
        {
            enrollment = new Enrollment
            {
                CourseId = req.CourseId, CycleId = req.CycleId, StudentId = studentId,
                EnrollmentDate = Today, Cancelled = false,
            };
            Db.Enrollments.Add(enrollment);
        }
        else if (enrollment.Cancelled)
        {
            // Re-enrolling after a cancellation re-activates the same row.
            enrollment.Cancelled = false;
            enrollment.CancellationReason = null;
            enrollment.EnrollmentDate = Today;
        }
        await Db.SaveChangesAsync();
        return Ok(new EnrollmentOut(enrollment.CourseId, enrollment.CycleId, enrollment.StudentId,
            enrollment.EnrollmentDate, enrollment.Cancelled, enrollment.CancellationReason));
    }

    [HttpPost("enrollments/{courseId}/{cycleId}/cancel")]
    public async Task<IActionResult> Cancel(string courseId, string cycleId, CancelEnrollmentRequest req)
    {
        var actor = await RequireStudentAsync();
        var enrollment = await Db.Enrollments.FindAsync(courseId, cycleId, actor.Student!.StudentId)
                         ?? throw new ApiException(404, "You are not enrolled in this course");
        enrollment.Cancelled = true;
        enrollment.CancellationReason = string.IsNullOrWhiteSpace(req.Reason) ? null : req.Reason.Trim();
        await Db.SaveChangesAsync();
        return Ok(new EnrollmentOut(enrollment.CourseId, enrollment.CycleId, enrollment.StudentId,
            enrollment.EnrollmentDate, enrollment.Cancelled, enrollment.CancellationReason));
    }

    /// <summary>My courses with progress: lessons done, classes attended, quiz results.</summary>
    [HttpGet("me/enrollments")]
    public async Task<IActionResult> MyEnrollments()
    {
        var actor = await RequireStudentAsync();
        var sid = actor.Student!.StudentId;
        var today = Today;

        var rows = await Db.Enrollments.Where(e => e.StudentId == sid)
            .OrderByDescending(e => e.EnrollmentDate)
            .Select(e => new
            {
                e.CourseId, e.CycleId,
                e.Offering.Course.CourseDescription,
                e.Offering.Cycle.CycleDescription,
                e.Offering.CourseStartDate, e.Offering.CourseEndDate,
                e.EnrollmentDate, e.Cancelled, e.CancellationReason,
            })
            .ToListAsync();

        var result = new List<MyEnrollmentOut>();
        foreach (var r in rows)
        {
            var courseId = r.CourseId;
            var cycleId = r.CycleId;
            var (total, done) = await LessonProgressAsync(sid, courseId);
            var held = await Db.Classes.CountAsync(c => c.CourseId == courseId && c.CycleId == cycleId && c.ClassDate <= today);
            var attended = await Db.AttendanceRecords.CountAsync(a => a.StudentId == sid && a.CourseId == courseId && a.CycleId == cycleId);
            var quizzes = await QuizProgressAsync(sid, courseId);
            result.Add(new MyEnrollmentOut(
                r.CourseId, r.CycleId, r.CourseDescription, r.CycleDescription, r.CourseStartDate, r.CourseEndDate,
                r.EnrollmentDate, r.Cancelled, r.CancellationReason,
                total, done.Count, Percent(done.Count, total), held, attended, quizzes));
        }
        return Ok(result);
    }

    /// <summary>My class schedule across all active enrolments.</summary>
    [HttpGet("me/classes")]
    public async Task<IActionResult> MyClasses()
    {
        var actor = await RequireStudentAsync();
        var sid = actor.Student!.StudentId;

        var rows = await Db.Classes
            .Where(c => c.Offering.Enrollments.Any(e => e.StudentId == sid && !e.Cancelled))
            .OrderBy(c => c.ClassDate).ThenBy(c => c.StartTime)
            .Select(c => new
            {
                c.CourseId, c.CycleId, c.ClassNo,
                c.Offering.Course.CourseDescription,
                c.Teacher.TeacherName,
                c.ClassTitle, c.ClassDate, c.StartTime, c.EndTime,
                Attended = c.Attendance.Any(a => a.StudentId == sid),
            })
            .ToListAsync();

        return Ok(rows.Select(r => new MyClassOut(
            r.CourseId, r.CycleId, r.ClassNo, r.CourseDescription, r.TeacherName,
            r.ClassTitle, r.ClassDate, r.StartTime, r.EndTime, r.Attended)).ToList());
    }
}
