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