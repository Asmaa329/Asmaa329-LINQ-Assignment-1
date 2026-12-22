using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;
using static System.Collections.Specialized.BitVector32;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);

var today = new DateTime(2026, 3, 15);
var inactiveCutoff = today.AddDays(-30);
//Q01
//Method syntax
var inactiveStudentsQuery = db.StudentList
    .Where(student =>
        student.User.LastLoginAtUtc == null ||
        student.User.LastLoginAtUtc < inactiveCutoff)
    .OrderBy(student => student.User.LastLoginAtUtc ?? DateTime.MinValue)
    .ThenBy(student => student.StudentNumber)
    .Select(student => new
    {
        student.StudentNumber,
        student.User.FirstName,
        student.User.LastName,
        student.User.LastLoginAtUtc
    })
    .ToList();

// Query syntax
var inactiveStudentsQueryy = (
    from student in db.StudentList
    where student.User.LastLoginAtUtc == null || student.User.LastLoginAtUtc < inactiveCutoff
    orderby (student.User.LastLoginAtUtc ?? DateTime.MinValue), student.StudentNumber
    select new
    {
        student.StudentNumber,
        student.User.FirstName,
        student.User.LastName,
        student.User.LastLoginAtUtc
    }
).ToList();

foreach (var item in inactiveStudentsQuery)
{
    var lastLoginText = item.LastLoginAtUtc.HasValue
        ? item.LastLoginAtUtc.Value.ToString("yyyy-MM-dd")
        : "never";
    Console.WriteLine($"{item.StudentNumber} {item.FirstName} {item.LastName} last login: {lastLoginText}");
}
//Q02
var firstModule = db.CourseList
       .Where(course => course.Code == "CS101")
       .SelectMany(course => course.Modules)
       .OrderBy(module => module.SortOrder)
       .First();

// Method syntax
var planMethod = firstModule.Lessons
    .OrderBy(lesson => lesson.SortOrder)
    .Select(lesson => new { lesson.Title, Minutes = lesson.EstimatedMinutes ?? 0 })
    .ToList();

// Query syntax
var planQuery = (from lesson in firstModule.Lessons
                 orderby lesson.SortOrder
                 select new { lesson.Title, Minutes = lesson.EstimatedMinutes ?? 0 })
    .ToList();

var totalMinutesMethod = planMethod.Sum(lesson => lesson.Minutes);
var count = 0;
foreach (var item in planMethod)
{
    Console.WriteLine($"{++count}. {item.Title} ({item.Minutes} min)");
}
Console.WriteLine($"Total: {totalMinutesMethod} min");


// Q03
var emptySections = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .Where(section => section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Name == "Enrolled") == 0)
    .OrderBy(section => section.SectionCode)
    .Select(section => new
    {
        section.SectionCode,
        CourseTitle = section.Course.Title,
        section.Capacity
    })
    .ToList();

foreach (var item in emptySections)
{
    Console.WriteLine($"{item.SectionCode} {item.CourseTitle} (capacity {item.Capacity})");
}

// Q04
var seniorInstructors = db.InstructorList
    .Where(instructor => instructor.Department.Code == "SE")
    .OrderBy(instructor => instructor.HireDate)
    .Take(5)
    .Select(instructor => new
    {
        instructor.HireDate,
        instructor.User.FirstName,
        instructor.User.LastName,
        instructor.AcademicTitle
    })
    .ToList();

foreach (var item in seniorInstructors)
{
    Console.WriteLine($"{item.HireDate:yyyy-MM-dd} {item.FirstName} {item.LastName}, {item.AcademicTitle}");
}

// Q05
var myWeek = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .SelectMany(section => section.Enrollments)
    .Where(enrollment =>
        enrollment.EnrollmentStatus.Name == "Enrolled" &&
        enrollment.Student.StudentNumber == "S202500108")
    .SelectMany(enrollment => enrollment.Section.MeetingSlots)
    .OrderBy(meetingSlot =>
        meetingSlot.DayCode == 'S' ? 0 :
        meetingSlot.DayCode == 'M' ? 1 :
        meetingSlot.DayCode == 'T' ? 2 :
        meetingSlot.DayCode == 'W' ? 3 :
        meetingSlot.DayCode == 'R' ? 4 :
        meetingSlot.DayCode == 'F' ? 5 : 99)
    .ThenBy(meetingSlot => meetingSlot.StartTime)
    .Select(meetingSlot => new
    {
        meetingSlot.DayCode,
        meetingSlot.StartTime,
        meetingSlot.EndTime,
        CourseCode = meetingSlot.Section.Course.Code,
        CourseTitle = meetingSlot.Section.Course.Title,
        meetingSlot.Section.Location
    })
    .ToList();

foreach (var item in myWeek)
{
    Console.WriteLine($"{item.DayCode} {item.StartTime:hh\\:mm}-{item.EndTime:hh\\:mm} {item.CourseCode} {item.CourseTitle} @ {item.Location}");
}

// Q06
var instructorSections = db.SectionInstructorList
    .Where(sectionInstructor =>
        sectionInstructor.Instructor.EmployeeNumber == "EMP-2015-1000" &&
        sectionInstructor.Section.Term.TermCode == "2026-SPRING")
    .Select(sectionInstructor => sectionInstructor.Section)
    .Select(section => new
    {
        section.SectionCode,
        EnrolledCount = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Name == "Enrolled"),
        WaitlistCount = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Name == "Waitlisted"),
        section.Capacity
    })
    .OrderByDescending(sectionSummary =>
        sectionSummary.Capacity == 0 ? 0 : (double)sectionSummary.EnrolledCount / sectionSummary.Capacity)
    .ThenByDescending(sectionSummary => sectionSummary.EnrolledCount)
    .ToList();

foreach (var item in instructorSections)
{
    var fillPercent = item.Capacity == 0
        ? 0
        : (int)Math.Round((double)item.EnrolledCount * 100 / item.Capacity);
    Console.WriteLine($"{item.SectionCode} {item.EnrolledCount}/{item.Capacity} ({fillPercent}%) waitlist {item.WaitlistCount}");
}

// Q07
var paymentSummary = db.PaymentMethodList
    .Select(paymentMethod => new
    {
        MethodName = paymentMethod.Name,
        Total = paymentMethod.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m,
        Largest = paymentMethod.Payments.Max(payment => (decimal?)payment.Amount) ?? 0m
    })
    .OrderByDescending(summary => summary.Total)
    .ToList();

foreach (var item in paymentSummary)
{
    Console.WriteLine($"{item.MethodName} {item.Total:N0} EGP largest {item.Largest:N0}");
}

// Q08
var freeInstructors = db.InstructorList
    .Where(instructor => !instructor.SectionAssignments.Any(
        sectionInstructor => sectionInstructor.Section.Term.TermCode == "2026-SPRING"))
    .Select(instructor => new
    {
        DepartmentCode = instructor.Department.Code,
        instructor.User.FirstName,
        instructor.User.LastName,
        instructor.AcademicTitle
    })
    .ToList();

foreach (var item in freeInstructors)
{
    Console.WriteLine($"{item.DepartmentCode} {item.FirstName} {item.LastName} ({item.AcademicTitle})");
}

// Q09
var searchTerm = "data";

var allSearchResults = db.CourseList
    .Where(course => course.Title.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
    .Select(course => new { Type = "Course", course.Code, Name = course.Title })
    .Concat(db.ProgramList
        .Where(program => program.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
        .Select(program => new { Type = "Program", program.Code, program.Name }))
    .Concat(db.DepartmentList
        .Where(department => department.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
        .Select(department => new { Type = "Department", department.Code, department.Name }))
    .ToList();

var coursesTab = allSearchResults
    .Where(result => result.Type == "Course")
    .OrderBy(result => result.Code)
    .ToList();

Console.WriteLine($"{allSearchResults.Count} results; Courses tab:");
foreach (var item in coursesTab)
{
    Console.WriteLine($"{item.Code} {item.Name}");
}

// Q10
var promotions = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .Where(section =>
        section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Name == "Enrolled") < section.Capacity)
    .Select(section => new
    {
        section.SectionCode,
        NextStudent = section.Enrollments
            .Where(enrollment => enrollment.EnrollmentStatus.Name == "Waitlisted" && enrollment.WaitlistPosition != null)
            .OrderBy(enrollment => enrollment.WaitlistPosition)
            .Select(enrollment => new
            {
                enrollment.Student.StudentNumber,
                Position = enrollment.WaitlistPosition
            })
            .FirstOrDefault()
    })
    .Where(sectionInfo => sectionInfo.NextStudent != null)
    .OrderBy(sectionInfo => sectionInfo.SectionCode)
    .ToList();

foreach (var item in promotions)
{
    Console.WriteLine($"{item.SectionCode}: promote {item.NextStudent!.StudentNumber} (waitlist #{item.NextStudent.Position})");
}

// Q11
var rosterPage2 = db.SectionList
    .Where(section => section.SectionCode == "CS101-T6-S1")
    .SelectMany(section => section.Enrollments)
    .Where(enrollment => enrollment.EnrollmentStatus.Name == "Enrolled")
    .OrderBy(enrollment => enrollment.Student.User.LastName)
    .ThenBy(enrollment => enrollment.Student.User.FirstName)
    .Skip(10)
    .Take(10)
    .Select(enrollment => new
    {
        enrollment.Student.User.LastName,
        enrollment.Student.User.FirstName
    })
    .ToList();

var formattedRoster = new List<string>();
foreach (var item in rosterPage2)
{
    formattedRoster.Add($"{item.LastName}, {item.FirstName}");
}
Console.WriteLine(string.Join(" | ", formattedRoster));

// Q12
var invoiceDetails = db.InvoiceList
    .Where(invoice => invoice.InvoiceNumber == "INV-2026-SPRING-S202100014")
    .Select(invoice => new
    {
        Items = invoice.Items.Select(invoiceItem => new
        {
            invoiceItem.Description,
            Amount = invoiceItem.LineAmount ?? (invoiceItem.Quantity * invoiceItem.UnitPrice)
        }).ToList(),
        invoice.TotalAmount,
        invoice.PaidAmount,
        Remaining = invoice.TotalAmount - invoice.PaidAmount
    })
    .FirstOrDefault();

if (invoiceDetails != null)
{
    foreach (var item in invoiceDetails.Items)
    {
        Console.WriteLine($"{item.Description} {item.Amount:0}");
    }
    Console.WriteLine($"Total {invoiceDetails.TotalAmount:0} Paid {invoiceDetails.PaidAmount:0.0} Remaining {invoiceDetails.Remaining:0.0}");
}

// Q13
var unpaidEmails = db.InvoiceList
    .Where(invoice => invoice.TotalAmount > invoice.PaidAmount)
    .Select(invoice => new
    {
        Email = invoice.Student.User.Email
    })
    .Distinct()
    .OrderBy(recipient => recipient.Email)
    .ToList();

var emailBatches = unpaidEmails
    .Chunk(100)
    .ToList();

foreach (var batch in emailBatches)
{
    Console.WriteLine($"batch of {batch.Length}: {batch.First().Email} .. {batch.Last().Email}");
}

// Q14
var targetStudent = db.StudentList
    .Where(student => student.StudentNumber == "S202400059")
    .Select(student => new
    {
        Program = student.Memberships
            .Where(membership => membership.IsActive)
            .Select(membership => membership.Program)
            .FirstOrDefault(),
        PassedCourses = student.Enrollments
            .Where(enrollment => enrollment.FinalScore != null && enrollment.FinalScore >= enrollment.Section.Course.PassingScore)
            .Select(enrollment => new
            {
                enrollment.Section.CourseId,
                Score = enrollment.FinalScore ?? 0m
            })
            .ToList()
    })
    .FirstOrDefault();

if (targetStudent != null && targetStudent.Program != null)
{
    var eligibleCourses = targetStudent.Program.ProgramCourses
        .Select(programCourse => programCourse.Course)
        .Where(course => !targetStudent.PassedCourses.Any(passed => passed.CourseId == course.Id))
        .Where(course => course.Prerequisites.All(prerequisite =>
            targetStudent.PassedCourses.Any(passed =>
                passed.CourseId == prerequisite.PrerequisiteCourseId &&
                passed.Score >= prerequisite.MinimumGradePercent)))
        .OrderBy(course => course.Code)
        .Select(course => new { course.Code })
        .ToList();

    Console.WriteLine($"{targetStudent.Program.Code}, passed {targetStudent.PassedCourses.Count} courses");
    var codes = new List<string>();
    foreach (var item in eligibleCourses)
    {
        codes.Add(item.Code);
    }
    Console.WriteLine(string.Join(", ", codes));
}

// Q15
var probationAbsences = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Student.CurrentGpa < 2.0m &&
        enrollment.EnrollmentStatus.Code == "ENROLLED" &&
        enrollment.Section.Term.TermCode == "2026-SPRING" &&
        enrollment.AttendanceRecords.Any(record => !record.AttendanceStatus.CountsAsPresent))
    .Select(enrollment => new
    {
        enrollment.Student.StudentNumber,
        enrollment.Student.CurrentGpa,
        CourseCode = enrollment.Section.Course.Code
    })
    .Distinct()
    .OrderBy(item => item.CurrentGpa)
    .ThenBy(item => item.StudentNumber)
    .ThenBy(item => item.CourseCode)
    .ToList();

foreach (var item in probationAbsences)
{
    Console.WriteLine($"{item.StudentNumber} {item.CurrentGpa:0.00} {item.CourseCode}");
}
//Q16
var commited_stugents = db.EnrollmentList
    .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING"
        && enrollment.AttendanceRecords.Any()
        && enrollment.AttendanceRecords.Count == enrollment.Section.AttendanceSessions.Count
        && enrollment.AttendanceRecords.All(record => record.AttendanceStatus.CountsAsPresent
            && record.MinutesLate == 0))
    .Select(enrollment => new
    {
        enrollment.Student.StudentNumber,
        enrollment.Section.Course.Code,
        enrollment.Section.AttendanceSessions.Count
    })
    .ToList();

foreach (var row in commited_stugents)
{
    Console.WriteLine($"{row.StudentNumber} {row.Code} {row.Count}");
}

// Q17
var atRiskStudents = db.StudentList
    .Where(student =>
        student.CurrentGpa < 2.0m &&
        student.Enrollments.Any(enrollment =>
            enrollment.Section.Term.TermCode == "2026-SPRING" &&
            enrollment.EnrollmentStatus.Name == "Enrolled"))
    .Select(student => new
    {
        student.StudentNumber,
        student.CurrentGpa,
        OwedAmount = student.Invoices
            .Where(invoice => invoice.TotalAmount > invoice.PaidAmount)
            .Sum(invoice => (decimal?)(invoice.TotalAmount - invoice.PaidAmount)) ?? 0m
    })
    .Where(studentSummary => studentSummary.OwedAmount > 0m)
    .OrderBy(studentSummary => studentSummary.CurrentGpa)
    .ThenByDescending(studentSummary => studentSummary.OwedAmount)
    .ToList();

foreach (var item in atRiskStudents)
{
    Console.WriteLine($"{item.StudentNumber} GPA {item.CurrentGpa:0.00} owes {item.OwedAmount:0.0}");
}

// Q18
var hardestCourses = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Section.Term.TermCode == "2025-SPRING" &&
        enrollment.FinalScore != null)
    .GroupBy(enrollment => enrollment.Section.Course.Code)
    .Select(courseGroup => new
    {
        CourseCode = courseGroup.Key,
        AvgScore = courseGroup.Average(enrollment => enrollment.FinalScore ?? 0m),
        MinScore = courseGroup.Min(enrollment => enrollment.FinalScore ?? 0m),
        MaxScore = courseGroup.Max(enrollment => enrollment.FinalScore ?? 0m)
    })
    .OrderBy(summary => summary.AvgScore)
    .Take(5)
    .ToList();

foreach (var item in hardestCourses)
{
    Console.WriteLine($"{item.CourseCode} avg {item.AvgScore:0.00} min {item.MinScore:0.00} max {item.MaxScore:0.00}");
}

// Q19
var transcript = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Student.StudentNumber == "S202300178" &&
        enrollment.FinalGrade != null)
    .OrderBy(enrollment => enrollment.Section.Term.StartDate)
    .ThenBy(enrollment => enrollment.Section.Course.Code)
    .Select(enrollment => new
    {
        TermCode = enrollment.Section.Term.TermCode,
        CourseCode = enrollment.Section.Course.Code,
        enrollment.FinalGrade,
        enrollment.FinalScore,
        enrollment.Section.Course.PassingScore,
        enrollment.Section.Course.CreditHours
    })
    .ToList();

foreach (var item in transcript)
{
    Console.WriteLine($"{item.TermCode} {item.CourseCode} {item.FinalGrade} {item.CreditHours:0}h");
}

var earnedCredits = transcript
    .Where(item => item.FinalScore != null && item.FinalScore >= item.PassingScore)
    .Sum(item => item.CreditHours);
var lastTerm = transcript.LastOrDefault()?.TermCode ?? "none";
Console.WriteLine($"Credits earned: {earnedCredits:0} | Last term: {lastTerm}");

// Q20
var coursesNeedingSection = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .GroupBy(section => section.Course.Code)
    .Select(courseGroup => new
    {
        CourseCode = courseGroup.Key,
        SectionCount = courseGroup.Count(),
        AllAtLeast80Percent = courseGroup.All(section =>
            section.Capacity > 0 &&
            (double)section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Name == "Enrolled") / section.Capacity >= 0.8),
        HasWaitlist = courseGroup.Any(section =>
            section.Enrollments.Any(enrollment => enrollment.EnrollmentStatus.Name == "Waitlisted"))
    })
    .Where(summary => summary.AllAtLeast80Percent && summary.HasWaitlist)
    .OrderByDescending(summary => summary.SectionCount)
    .ToList();

foreach (var item in coursesNeedingSection)
{
    Console.WriteLine($"{item.CourseCode}: {item.SectionCount} sections");
}