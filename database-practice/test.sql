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
('Artificial Intelligence', 'Learn AI and machine learning', 60),
('MACHINE LEARNING', 'Learn AI VS machine learning', 40);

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