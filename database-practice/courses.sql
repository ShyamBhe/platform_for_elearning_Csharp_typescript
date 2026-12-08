
-- 1. Create the courses table
CREATE TABLE public.courses (
    course_id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    course_name VARCHAR(150) NOT NULL,
    description TEXT,
    duration_hours INTEGER,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- 2. Insert five courses
INSERT INTO public.courses
(course_name, description, duration_hours)
VALUES
('Python Programming', 'Learn Python fundamentals', 40),
('C# Development', 'Learn C# and ASP.NET Core', 50),
('Database Management', 'Learn SQL and PostgreSQL', 30),
('Web Development', 'Learn React and TypeScript', 45),
('Artificial Intelligence', 'Learn AI and machine learning', 60);

-- 3. Retrieve all courses
SELECT *
FROM public.courses
ORDER BY course_id ASC;

-- 3. Retrieve all courses and duration and when it was created
SELECT course_name, duration_hours, created_at
FROM public.courses;

SELECT *
FROM public.courses
WHERE duration_hours > 40;

SELECT *
FROM public.courses
ORDER BY duration_hours DESC;

CREATE TABLE public.enrollments (
    enrollment_id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

    student_id INTEGER NOT NULL,

    course_id INTEGER NOT NULL,

    enrollment_date DATE DEFAULT CURRENT_DATE,

    CONSTRAINT fk_student
        FOREIGN KEY (student_id)
        REFERENCES public.students(student_id),

    CONSTRAINT fk_course
        FOREIGN KEY (course_id)
        REFERENCES public.courses(course_id),

    CONSTRAINT unique_student_course
        UNIQUE (student_id, course_id)
);


SELECT student_id, student_name
FROM public.students
ORDER BY student_id;

SELECT course_id, course_name
FROM public.courses
ORDER BY course_id;

SELECT *
FROM public.enrollments;
INSERT INTO public.enrollments
(student_id, course_id)
VALUES
(1, 1);

SELECT *
FROM public.students
ORDER BY student_id;

SELECT
    column_name,
    data_type,
    column_default,
    is_nullable
FROM information_schema.columns
WHERE table_schema = 'public'
AND table_name = 'students'
ORDER BY ordinal_position;

INSERT INTO public.students
(student_name, email, birth_date)
VALUES
('Alice Johnson', 'alice@example.com', '2000-03-15'),
('John Smith', 'john@example.com', '1999-07-22'),
('Sarah Brown', 'sarah@example.com', '2001-11-10');

SELECT course_id, course_name
FROM public.courses
ORDER BY course_id;

SELECT *
FROM public.enrollments;


INSERT INTO public.enrollments
(student_id, course_id)
VALUES
(2, 2);

SELECT
    e.enrollment_id,
    s.student_name,
    c.course_name,
    e.enrollment_date
FROM public.enrollments AS e
INNER JOIN public.students AS s
    ON e.student_id = s.student_id
INNER JOIN public.courses AS c
    ON e.course_id = c.course_id
ORDER BY e.enrollment_id;