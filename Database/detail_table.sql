CREATE TABLE tb_det_log (
    id SERIAL PRIMARY KEY,
    master_id INT NOT NULL,
    paso_etiqueta INT NOT NULL,
    posicion_x INT NOT NULL,
    posicion_y INT NOT NULL,
    CONSTRAINT fk_master_control FOREIGN KEY (master_id) 
        REFERENCES tb_master_control(id) ON DELETE CASCADE
);