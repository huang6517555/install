from multiprocessing import Process

def worker():
    pass

if __name__ == "__main__":
    Process(target=worker).start()
