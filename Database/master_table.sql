CREATE TABLE tb_master_control (
    id SERIAL PRIMARY KEY,
    fecha_sistema TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    tamano_n INT NOT NULL,
    despegue_x INT NOT NULL,
    despegue_y INT NOT NULL
);