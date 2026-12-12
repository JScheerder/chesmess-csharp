SELECT
    g.round,
    g.table_number,
    COALESCE(p1.name, 'Bye') AS participant_one,
    COALESCE(p2.name, 'Bye') AS participant_two,
    g.score_one,
    g.score_two
FROM games AS g
LEFT JOIN participants AS p1 ON p1.id = g.participant_one_id
LEFT JOIN participants AS p2 ON p2.id = g.participant_two_id
ORDER BY g.round, g.table_number, g.participant_one_id, g.participant_two_id;